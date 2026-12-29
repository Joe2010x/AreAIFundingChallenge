using FundingAssistant.Core.Tools;

namespace FundingAssistant.Api;

public static class BusinessEndpoints
{
    public static void MapBusinesses(this WebApplication app)
    {
        // SCB businesses with a workplace in Åre (2321) — live API with CSV fallback.
        app.MapGet("/api/businesses", async (FundingTools tools, CancellationToken ct) =>
        {
            var result = await tools.ListBusinessesAsync(ct);

            return Results.Ok(new
            {
                municipalityCode = "2321",
                municipalityName = "Åre",
                dataSource = result.DataSource,
                warning = result.Warning,
                count = result.Workplaces.Count,
                businesses = result.Workplaces.Select(w => new
                {
                    orgNumber = w.BusinessOrgNumber,
                    companyName = w.CompanyName,
                    legalForm = w.LegalForm,
                    municipalityCode = w.MunicipalityCode,
                    workplaceId = w.WorkplaceId,
                    sniCode = w.SniCode,
                    industry = FundingTools.IndustryFromSni(w.SniCode),
                    address = w.Address,
                    employees = w.Employees
                })
            });
        });

        // Historical funding records for one organisation number.
        app.MapGet("/api/businesses/{orgNumber}/history", (string orgNumber, FundingTools tools) =>
        {
            var records = tools.GetFundingHistory(orgNumber);
            return Results.Ok(new
            {
                orgNumber,
                count = records.Count,
                records,
                note = "Absence of a record does not mean the business never received funding."
            });
        });

        // Search the historical decisions.
        app.MapGet("/api/records/search", (string? q, int? year, FundingTools tools) =>
        {
            var records = tools.SearchFundingHistory(q, year);
            return Results.Ok(new { count = records.Count, records });
        });
    }
}
