using Microsoft.AspNetCore.Mvc;
using Ohrm.Api.Security;
using Ohrm.Core.Admin;
using Ohrm.Core.Api;
using Ohrm.Domain.Entities;

namespace Ohrm.Api.Controllers;

/// <summary>Body of bulk-delete requests whose ids are strings: <c>{"ids": ["USD", "EUR"]}</c>.</summary>
public sealed record StringIdsRequest(IReadOnlyList<string>? Ids);

public sealed record NameRequest(string? Name);

/// <summary>CRUD endpoints shared by the "name only" master data. The derived class supplies the route and the legacy API name (class-level attributes).</summary>
public abstract class NamedController<T> : ControllerBase where T : class, new()
{
    private readonly NamedService<T> _service;

    protected NamedController(NamedService<T> service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, _service.SortFields, _service.SortFields.First(), allowUnlimited: true);
        var page = await _service.ListAsync(q, ct);
        return Ok(ApiResponse.List<NameView>(page.Items, page.Total));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(await _service.GetAsync(id, ct)));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] NameRequest request, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(await _service.CreateAsync(new NameInput(request.Name), ct)));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] NameRequest request, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(await _service.UpdateAsync(id, new NameInput(request.Name), ct)));
    }

    [HttpDelete]
    public async Task<IActionResult> Delete([FromBody] IdsRequest request, CancellationToken ct)
    {
        return Ok(ApiResponse.Ok(await _service.DeleteAsync(IdList.Require(request.Ids), ct)));
    }
}

[ApiController]
[Route("api/v2/admin/nationalities")]
[LegacyApi(@"OrangeHRM\Admin\Api\NationalityAPI")]
public sealed class NationalitiesController : NamedController<Nationality>
{
    public NationalitiesController(NationalityService service) : base(service) { }
}

[ApiController]
[Route("api/v2/admin/educations")]
[LegacyApi(@"OrangeHRM\Admin\Api\EducationAPI")]
public sealed class EducationController : NamedController<Education>
{
    public EducationController(EducationService service) : base(service) { }
}

[ApiController]
[Route("api/v2/admin/licenses")]
[LegacyApi(@"OrangeHRM\Admin\Api\LicenseAPI")]
public sealed class LicensesController : NamedController<License>
{
    public LicensesController(LicenseService service) : base(service) { }
}

[ApiController]
[Route("api/v2/admin/languages")]
[LegacyApi(@"OrangeHRM\Admin\Api\LanguageAPI")]
public sealed class LanguagesController : NamedController<Language>
{
    public LanguagesController(LanguageService service) : base(service) { }
}

[ApiController]
[Route("api/v2/admin/memberships")]
[LegacyApi(@"OrangeHRM\Admin\Api\MembershipAPI")]
public sealed class MembershipsController : NamedController<Membership>
{
    public MembershipsController(MembershipService service) : base(service) { }
}

/// <summary>Skills (SkillAPI): name and an optional description.</summary>
[ApiController]
[Route("api/v2/admin/skills")]
[LegacyApi(@"OrangeHRM\Admin\Api\SkillAPI")]
public sealed class SkillsController : ControllerBase
{
    private readonly SkillService _service;

    public SkillsController(SkillService service)
    {
        _service = service;
    }

    public sealed record SkillRequest(string? Name, string? Description);

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, SkillService.SortFields, "s.name", allowUnlimited: true);
        var page = await _service.ListAsync(q, ct);
        return Ok(ApiResponse.List<SkillView>(page.Items, page.Total));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct) => Ok(ApiResponse.Ok(await _service.GetAsync(id, ct)));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SkillRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.CreateAsync(new SkillInput(r.Name, r.Description), ct)));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] SkillRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.UpdateAsync(id, new SkillInput(r.Name, r.Description), ct)));

    [HttpDelete]
    public async Task<IActionResult> Delete([FromBody] IdsRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.DeleteAsync(IdList.Require(r.Ids), ct)));
}

/// <summary>Locations (LocationAPI). List filters: name, city, countryCode (contains / contains / exact).</summary>
[ApiController]
[Route("api/v2/admin/locations")]
[LegacyApi(@"OrangeHRM\Admin\Api\LocationAPI")]
public sealed class LocationsController : ControllerBase
{
    private readonly LocationService _service;

    public LocationsController(LocationService service)
    {
        _service = service;
    }

    public sealed record LocationRequest(string? Name, string? CountryCode, string? Province, string? City, string? Address, string? ZipCode, string? Phone, string? Fax, string? Note);

    private static LocationInput ToInput(LocationRequest r)
        => new LocationInput(r.Name, r.CountryCode, r.Province, r.City, r.Address, r.ZipCode, r.Phone, r.Fax, r.Note);

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder,
        [FromQuery] string? name, [FromQuery] string? city, [FromQuery] string? countryCode, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, LocationService.SortFields, "location.name", allowUnlimited: true);
        var page = await _service.ListAsync(q, name, city, countryCode, ct);
        return Ok(ApiResponse.List<LocationView>(page.Items, page.Total));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct) => Ok(ApiResponse.Ok(await _service.GetAsync(id, ct)));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] LocationRequest r, CancellationToken ct) => Ok(ApiResponse.Ok(await _service.CreateAsync(ToInput(r), ct)));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] LocationRequest r, CancellationToken ct) => Ok(ApiResponse.Ok(await _service.UpdateAsync(id, ToInput(r), ct)));

    [HttpDelete]
    public async Task<IActionResult> Delete([FromBody] IdsRequest r, CancellationToken ct) => Ok(ApiResponse.Ok(await _service.DeleteAsync(IdList.Require(r.Ids), ct)));
}

/// <summary>Pay grades (PayGradeAPI) and their currencies (PayGradeCurrencyAPI, PayGradeAllowedCurrencyAPI).</summary>
[ApiController]
[Route("api/v2/admin/pay-grades")]
public sealed class PayGradesController : ControllerBase
{
    private const string GradeApi = @"OrangeHRM\Admin\Api\PayGradeAPI";
    private const string CurrencyApi = @"OrangeHRM\Admin\Api\PayGradeCurrencyAPI";
    private const string AllowedApi = @"OrangeHRM\Admin\Api\PayGradeAllowedCurrencyAPI";

    private readonly PayGradeService _service;

    public PayGradesController(PayGradeService service)
    {
        _service = service;
    }

    public sealed record CurrencyRequest(string? CurrencyId, double? MinSalary, double? MaxSalary);

    [HttpGet]
    [LegacyApi(GradeApi)]
    public async Task<IActionResult> List([FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, PayGradeService.SortFields, "pg.name", allowUnlimited: true);
        var page = await _service.ListAsync(q, ct);
        return Ok(ApiResponse.List<NameView>(page.Items, page.Total));
    }

    [HttpGet("{id:int}")]
    [LegacyApi(GradeApi)]
    public async Task<IActionResult> Get(int id, CancellationToken ct) => Ok(ApiResponse.Ok(await _service.GetAsync(id, ct)));

    [HttpPost]
    [LegacyApi(GradeApi)]
    public async Task<IActionResult> Create([FromBody] NameRequest r, CancellationToken ct) => Ok(ApiResponse.Ok(await _service.CreateAsync(new NameInput(r.Name), ct)));

    [HttpPut("{id:int}")]
    [LegacyApi(GradeApi)]
    public async Task<IActionResult> Update(int id, [FromBody] NameRequest r, CancellationToken ct) => Ok(ApiResponse.Ok(await _service.UpdateAsync(id, new NameInput(r.Name), ct)));

    [HttpDelete]
    [LegacyApi(GradeApi)]
    public async Task<IActionResult> Delete([FromBody] IdsRequest r, CancellationToken ct) => Ok(ApiResponse.Ok(await _service.DeleteAsync(IdList.Require(r.Ids), ct)));

    [HttpGet("{payGradeId:int}/currencies")]
    [LegacyApi(CurrencyApi)]
    public async Task<IActionResult> ListCurrencies(int payGradeId, [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, PayGradeService.CurrencySortFields, "ct.name", allowUnlimited: true);
        var page = await _service.ListCurrenciesAsync(payGradeId, q, ct);
        return Ok(ApiResponse.List<PayGradeCurrencyView>(page.Items, page.Total));
    }

    // Declared before {currencyId} so that "allowed" is not taken as a currency id.
    [HttpGet("{payGradeId:int}/currencies/allowed")]
    [LegacyApi(AllowedApi)]
    public async Task<IActionResult> AllowedCurrencies(int payGradeId, [FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, PayGradeService.AllowedCurrencySortFields, "ct.name", allowUnlimited: true);
        var page = await _service.AllowedCurrenciesAsync(payGradeId, q, ct);
        return Ok(ApiResponse.List<CurrencyTypeView>(page.Items, page.Total));
    }

    [HttpGet("{payGradeId:int}/currencies/{currencyId}")]
    [LegacyApi(CurrencyApi)]
    public async Task<IActionResult> GetCurrency(int payGradeId, string currencyId, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.GetCurrencyAsync(payGradeId, currencyId, ct)));

    [HttpPost("{payGradeId:int}/currencies")]
    [LegacyApi(CurrencyApi)]
    public async Task<IActionResult> AddCurrency(int payGradeId, [FromBody] CurrencyRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.SaveCurrencyAsync(payGradeId, r.CurrencyId, new PayGradeCurrencyInput(r.CurrencyId, r.MinSalary, r.MaxSalary), ct)));

    [HttpPut("{payGradeId:int}/currencies/{currencyId}")]
    [LegacyApi(CurrencyApi)]
    public async Task<IActionResult> UpdateCurrency(int payGradeId, string currencyId, [FromBody] CurrencyRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.SaveCurrencyAsync(payGradeId, r.CurrencyId ?? currencyId, new PayGradeCurrencyInput(currencyId, r.MinSalary, r.MaxSalary), ct)));

    [HttpDelete("{payGradeId:int}/currencies")]
    [LegacyApi(CurrencyApi)]
    public async Task<IActionResult> DeleteCurrencies(int payGradeId, [FromBody] StringIdsRequest r, CancellationToken ct)
    {
        if (r.Ids == null || r.Ids.Count == 0 || r.Ids.Count > IdList.MaxIds)
        {
            throw new InvalidParamApiException("ids", "Required");
        }
        return Ok(ApiResponse.Ok(await _service.DeleteCurrenciesAsync(payGradeId, r.Ids.Distinct().ToList(), ct)));
    }
}

/// <summary>Work shifts (WorkShiftAPI). startTime/endTime are "HH:mm"; hoursPerDay is computed by the server.</summary>
[ApiController]
[Route("api/v2/admin/work-shifts")]
[LegacyApi(@"OrangeHRM\Admin\Api\WorkShiftAPI")]
public sealed class WorkShiftsController : ControllerBase
{
    private readonly WorkShiftService _service;

    public WorkShiftsController(WorkShiftService service)
    {
        _service = service;
    }

    public sealed record WorkShiftRequest(string? Name, System.Text.Json.JsonElement? HoursPerDay, string? StartTime, string? EndTime, IReadOnlyList<int>? EmpNumbers);

    /// <summary>hoursPerDay arrives as a string in the original API; a JSON number is accepted too.</summary>
    private static string? Hours(WorkShiftRequest r) => r.HoursPerDay is { } v
        ? (v.ValueKind == System.Text.Json.JsonValueKind.String ? v.GetString() : v.ValueKind == System.Text.Json.JsonValueKind.Number ? v.GetRawText() : null)
        : null;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? limit, [FromQuery] string? offset, [FromQuery] string? sortField, [FromQuery] string? sortOrder, CancellationToken ct)
    {
        var q = ListQuery.Parse(limit, offset, sortField, sortOrder, WorkShiftService.SortFields, "workShift.name", allowUnlimited: true);
        var page = await _service.ListAsync(q, ct);
        return Ok(ApiResponse.List<WorkShiftView>(page.Items, page.Total));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct) => Ok(ApiResponse.Ok(await _service.GetAsync(id, ct)));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] WorkShiftRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.CreateAsync(new WorkShiftInput(r.Name, Hours(r), r.StartTime, r.EndTime, r.EmpNumbers), ct)));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] WorkShiftRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.UpdateAsync(id, new WorkShiftInput(r.Name, Hours(r), r.StartTime, r.EndTime, r.EmpNumbers), ct)));

    [HttpDelete]
    public async Task<IActionResult> Delete([FromBody] IdsRequest r, CancellationToken ct) => Ok(ApiResponse.Ok(await _service.DeleteAsync(IdList.Require(r.Ids), ct)));
}

/// <summary>Organization general information (OrganizationAPI).</summary>
[ApiController]
[Route("api/v2/admin/organization")]
[LegacyApi(@"OrangeHRM\Admin\Api\OrganizationAPI")]
public sealed class OrganizationController : ControllerBase
{
    private readonly OrganizationService _service;

    public OrganizationController(OrganizationService service)
    {
        _service = service;
    }

    public sealed record OrganizationRequest(
        string? Name, string? TaxId, string? RegistrationNumber, string? Phone, string? Fax, string? Email, string? Country,
        string? Province, string? City, string? ZipCode, string? Street1, string? Street2, string? Note);

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) => Ok(ApiResponse.Ok(await _service.GetAsync(ct)));

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] OrganizationRequest r, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _service.UpdateAsync(new OrganizationInput(
            r.Name, r.TaxId, r.RegistrationNumber, r.Phone, r.Fax, r.Email, r.Country, r.Province, r.City, r.ZipCode, r.Street1, r.Street2, r.Note), ct)));
}
