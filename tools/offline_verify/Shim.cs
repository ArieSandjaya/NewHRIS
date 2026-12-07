using System;using System.Collections;using System.Collections.Generic;using System.Linq;using System.Reflection;
namespace Xunit {
 [AttributeUsage(AttributeTargets.Method)] public class FactAttribute:Attribute{}
 [AttributeUsage(AttributeTargets.Method)] public class TheoryAttribute:Attribute{}
 [AttributeUsage(AttributeTargets.Method,AllowMultiple=true)] public class InlineDataAttribute:Attribute{ public object?[] Data; public InlineDataAttribute(params object?[] d){Data=d;} }
 public class AssertException:Exception{ public AssertException(string m):base(m){} }
 public static class Assert {
  static bool Eq(object? a,object? b){
    if(a==null||b==null) return a==null&&b==null;
    if(a is string||b is string) return Equals(a,b);
    if(a is IEnumerable ea && b is IEnumerable eb){ var la=ea.Cast<object?>().ToList(); var lb=eb.Cast<object?>().ToList(); return la.Count==lb.Count && la.Zip(lb,Eq).All(x=>x); }
    return Equals(a,b);
  }
  static string S(object? o)=> o==null?"null": o is string s? s : o is IEnumerable e? "["+string.Join(", ",e.Cast<object?>().Select(S))+"]" : o.ToString()!;
  public static void Equal<T>(T expected,T actual){ if(!Eq(expected,actual)) throw new AssertException($"Equal failed. expected={S(expected)} actual={S(actual)}"); }
  public static void Equal<T>(IEnumerable<T> expected,IEnumerable<T> actual){ if(!Eq(expected,actual)) throw new AssertException($"Equal failed. expected={S(expected)} actual={S(actual)}"); }
  public static void Equal(double expected,double actual,int precision){ if(Math.Round(expected,precision)!=Math.Round(actual,precision)) throw new AssertException($"Equal failed. expected={expected} actual={actual}"); }
  public static void True(bool v){ if(!v) throw new AssertException("expected true"); }
  public static void False(bool v){ if(v) throw new AssertException("expected false"); }
  public static void Null(object? v){ if(v!=null) throw new AssertException("expected null, got "+S(v)); }
  public static void Empty(IEnumerable e){ if(e.Cast<object?>().Any()) throw new AssertException("expected empty, got "+S(e)); }
  public static T Single<T>(IEnumerable<T> e){ var l=e.ToList(); if(l.Count!=1) throw new AssertException("expected single, got "+l.Count); return l[0]; }
  public static void All<T>(IEnumerable<T> e,Action<T> a){ foreach(var x in e) a(x); }
  public static void Contains<T>(T item,IEnumerable<T> e){ if(!e.Contains(item)) throw new AssertException("collection does not contain "+S(item)); }
  public static void Contains<T>(IEnumerable<T> e,Predicate<T> p){ if(!e.Any(x=>p(x))) throw new AssertException("no match"); }
  public static T Throws<T>(Action a) where T:Exception { try{a();}catch(T ex){return ex;} catch(Exception ex){ throw new AssertException("wrong exception "+ex.GetType().Name);} throw new AssertException("no exception"); }
 }
}
public static class Program {
 public static int Main(string[] args){
  int pass=0,fail=0;
  foreach(var t in typeof(Program).Assembly.GetTypes().Where(t=>t.IsClass&&t.IsPublic&&t.Namespace=="Ohrm.Core.Tests")){
   foreach(var m in t.GetMethods()){
    var fact=m.GetCustomAttribute<Xunit.FactAttribute>(); var theory=m.GetCustomAttribute<Xunit.TheoryAttribute>();
    if(fact==null&&theory==null) continue;
    var rows= theory!=null ? m.GetCustomAttributes<Xunit.InlineDataAttribute>().Select(a=>a.Data ?? new object?[]{ null }).ToList() : new List<object?[]>{ new object?[0] };
    foreach(var row in rows){
      try{
        var ps=m.GetParameters(); var args2=new object?[ps.Length];
        for(int i=0;i<ps.Length;i++){ var v=row[i]; var pt=Nullable.GetUnderlyingType(ps[i].ParameterType)??ps[i].ParameterType; args2[i]= v==null?null:(pt.IsInstanceOfType(v)?v:Convert.ChangeType(v,pt,System.Globalization.CultureInfo.InvariantCulture)); }
        var inst=Activator.CreateInstance(t); m.Invoke(inst,args2); pass++;
      }catch(Exception ex){ fail++; var inner=ex is TargetInvocationException tie? tie.InnerException!:ex; Console.WriteLine($"FAIL {t.Name}.{m.Name}({string.Join(",",row.Select(x=>x?.ToString()))}): {inner.Message}"); }
    }
   }
  }
  Console.WriteLine($"passed={pass} failed={fail}"); return fail==0?0:1;
 }
}
