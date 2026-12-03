using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>hs_hr_emp_contract_extend</c> (Pim module).</summary>
public class EmpContract
{
    public decimal ContractId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int EmpNumber { get; set; }
    public Employee Employee { get; set; } = null!;
}
