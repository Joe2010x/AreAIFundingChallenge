namespace FundingAssistant.Mcp;

public partial class McpProtocol
{
    private object[] ToolDefinitions() => new object[]
    {
        new
        {
            name = "funding_overview",
            description = "Åre funding overview: business count, confirmed 2025 support (SEK), award decisions, open opportunities.",
            inputSchema = new { type = "object", properties = new { }, required = Array.Empty<string>() }
        },
        new
        {
            name = "funding_source_status",
            description = "Which data sources are live, which are running on a fallback, and which are unavailable — plus the environment variable that would enable each one.",
            inputSchema = new { type = "object", properties = new { }, required = Array.Empty<string>() }
        },
        new
        {
            name = "scb_list_businesses",
            description = "List SCB-registered businesses with a workplace in Åre (municipality 2321). Reports whether the live API or the CSV fallback answered.",
            inputSchema = new { type = "object", properties = new { }, required = Array.Empty<string>() }
        },
        new
        {
            name = "are_context",
            description = "Live Åre (2321) context statistics: SCB BAS employment and the Kolada unemployment KPI. Fields are null when an API does not answer — never invented.",
            inputSchema = new { type = "object", properties = new { }, required = Array.Empty<string>() }
        },
        new
        {
            name = "funding_history",
            description = "Historical funding records for one organisation number (confirmed, reported or unverified).",
            inputSchema = new
            {
                type = "object",
                properties = new { orgNumber = new { type = "string" } },
                required = new[] { "orgNumber" }
            }
        },
        new
        {
            name = "funding_search",
            description = "Search funding decisions by company name, org number or support type; optional year filter.",
            inputSchema = new
            {
                type = "object",
                properties = new { query = new { type = "string" }, year = new { type = "integer" } },
                required = Array.Empty<string>()
            }
        },
        new
        {
            name = "funding_opportunities",
            description = "List funding opportunities, filterable by funding type, status and industry. Status is computed — a closed call is never shown as open.",
            inputSchema = new
            {
                type = "object",
                properties = new
                {
                    fundingType = new { type = "string", @enum = new[] { "Grant", "Loan", "TaxRelief" } },
                    status = new { type = "string", @enum = new[] { "Open", "ClosingSoon", "Closed", "NeedsVerification" } },
                    industry = new { type = "string" }
                },
                required = Array.Empty<string>()
            }
        },
        new
        {
            name = "funding_roadmap",
            description = "Full funding roadmap for one business: past grants, available now, deadlines, possibly missed. Pass orgNumber for the no-questionnaire path, or profile fields.",
            inputSchema = new
            {
                type = "object",
                properties = new
                {
                    orgNumber = new { type = "string" },
                    companyName = new { type = "string" },
                    location = new { type = "string" },
                    industry = new { type = "string" },
                    employees = new { type = "integer" },
                    fundingPurpose = new { type = "string" },
                    projectDescription = new { type = "string" }
                },
                required = Array.Empty<string>()
            }
        },
        new
        {
            name = "funding_explain",
            description = "Explain why an opportunity matches a business, using the computed rule results. Guidance only — not a funding decision.",
            inputSchema = new
            {
                type = "object",
                properties = new
                {
                    opportunityId = new { type = "string" },
                    orgNumber = new { type = "string" },
                    companyName = new { type = "string" },
                    location = new { type = "string" },
                    industry = new { type = "string" },
                    employees = new { type = "integer" },
                    fundingPurpose = new { type = "string" },
                    projectDescription = new { type = "string" }
                },
                required = new[] { "opportunityId" }
            }
        },
        new
        {
            name = "funding_draft_application",
            description = "Draft an application (business description, proposal, budget, impact) with [CONFIRM: ...] placeholders for missing data.",
            inputSchema = new
            {
                type = "object",
                properties = new
                {
                    opportunityId = new { type = "string" },
                    orgNumber = new { type = "string" },
                    companyName = new { type = "string" },
                    location = new { type = "string" },
                    industry = new { type = "string" },
                    employees = new { type = "integer" },
                    fundingPurpose = new { type = "string" },
                    projectDescription = new { type = "string" }
                },
                required = new[] { "opportunityId" }
            }
        }
    };
}
