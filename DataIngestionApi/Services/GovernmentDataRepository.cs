using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DataIngestionApi.Models;
using Microsoft.Data.SqlClient;

namespace DataIngestionApi.Services;

public sealed class GovernmentDataRepository(
    string connectionString,
    ILogger<GovernmentDataRepository> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<DateTime?> GetLastSuccessfulSyncUtcAsync(string sourceName, CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandType = System.Data.CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_DataSyncState_GetLastSuccessful";
        command.Parameters.AddWithValue("@SourceName", sourceName);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is DateTime value ? DateTime.SpecifyKind(value, DateTimeKind.Utc) : null;
    }

    public async Task<DateTime> GetDatabaseUtcNowAsync(CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        logger.LogDebug("Reading database UTC time before Grants.gov ingestion.");
        try
        {
            await using var connection = await OpenConnectionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.StoredProcedure;
            command.CommandText = "dbo.usp_DataSync_GetUtcNow";
            var result = await command.ExecuteScalarAsync(cancellationToken);
            var databaseUtcNow = result is DateTime value
                ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
                : throw new InvalidOperationException("The database did not return its current UTC time.");
            logger.LogDebug("Read database UTC time in {ElapsedMilliseconds} ms.", stopwatch.ElapsedMilliseconds);
            return databaseUtcNow;
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Failed to read database UTC time after {ElapsedMilliseconds} ms.", stopwatch.ElapsedMilliseconds);
            throw;
        }
    }

    public async Task<bool> SaveGrantOpportunityHitAsync(
        GrantsGovOpportunityHit hit,
        string searchJson,
        string searchContentHash,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        logger.LogDebug("Persisting Grants.gov search record {OpportunityId}.", hit.Id);
        try
        {
            await using var connection = await OpenConnectionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.StoredProcedure;
            command.CommandText = "dbo.usp_GrantOpportunity_ScheduledUpsert";
            command.CommandTimeout = 60;
            command.Parameters.AddWithValue("@OpportunityId", hit.Id);
            command.Parameters.AddWithValue("@NoticeId", $"GRANTS_GOV:{hit.Id}");
            command.Parameters.AddWithValue("@OpportunityNumber", (object?)hit.Number ?? DBNull.Value);
            command.Parameters.AddWithValue("@Title", (object?)hit.Title ?? DBNull.Value);
            command.Parameters.AddWithValue("@Agency", (object?)hit.AgencyName ?? DBNull.Value);
            command.Parameters.AddWithValue("@AgencyCode", (object?)hit.AgencyCode ?? DBNull.Value);
            command.Parameters.AddWithValue("@OpportunityStatus", (object?)hit.OpportunityStatus ?? DBNull.Value);
            command.Parameters.AddWithValue("@DocumentType", (object?)hit.DocumentType ?? DBNull.Value);
            command.Parameters.AddWithValue("@OpenDate", ParseDateTime(hit.OpenDate) is { } openDate ? openDate : DBNull.Value);
            command.Parameters.AddWithValue("@CloseDate", ParseDateTime(hit.CloseDate) is { } closeDate ? closeDate : DBNull.Value);
            command.Parameters.AddWithValue("@AssistanceListingsJson", JsonSerializer.Serialize(hit.AssistanceListings ?? [], JsonOptions));
            command.Parameters.AddWithValue("@SearchJson", searchJson);
            command.Parameters.AddWithValue("@SearchContentHash", searchContentHash);
            var result = await command.ExecuteScalarAsync(cancellationToken);
            var shouldFetchDetails = result is bool value
                ? value
                : throw new InvalidOperationException("The Grants.gov opportunity upsert did not return its detail-fetch state.");
            logger.LogDebug(
                "Persisted Grants.gov search record {OpportunityId} in {ElapsedMilliseconds} ms; detail fetch required: {ShouldFetchDetails}.",
                hit.Id,
                stopwatch.ElapsedMilliseconds,
                shouldFetchDetails);
            return shouldFetchDetails;
        }
        catch (SqlException exception)
        {
            logger.LogError(
                exception,
                "Failed to persist Grants.gov search record {OpportunityId} after {ElapsedMilliseconds} ms.",
                hit.Id,
                stopwatch.ElapsedMilliseconds);
            throw;
        }
    }

    public async Task SaveGrantOpportunityDetailsAsync(
        GrantsGovOpportunityHit hit,
        JsonElement detail,
        string searchContentHash,
        CancellationToken cancellationToken)
    {
        var synopsis = GetObject(detail, "synopsis");
        var applicantTypes = GetJsonProperty(synopsis, "applicantTypes");
        var fundingInstruments = GetJsonProperty(synopsis, "fundingInstruments");
        var fundingCategories = GetJsonProperty(synopsis, "fundingActivityCategories");
        var assistanceListings = GetJsonProperty(detail, "alns");
        var detailJson = detail.GetRawText();
        var canonicalDetailJson = CanonicalizeJson(detail);
        var detailContentHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalDetailJson)));
        var description = GetString(synopsis, "synopsisDesc");
        var opportunityNumber = GetString(detail, "opportunityNumber") ?? hit.Number;

        var stopwatch = Stopwatch.StartNew();
        logger.LogDebug("Persisting Grants.gov details for opportunity {OpportunityId}.", hit.Id);
        try
        {
            await using var connection = await OpenConnectionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.StoredProcedure;
            command.CommandText = "dbo.usp_GrantOpportunity_DetailsUpsert";
            command.CommandTimeout = 60;
            command.Parameters.AddWithValue("@OpportunityId", hit.Id);
            command.Parameters.AddWithValue("@OpportunityNumber", (object?)opportunityNumber ?? DBNull.Value);
            command.Parameters.AddWithValue("@Description", (object?)description ?? DBNull.Value);
            command.Parameters.AddWithValue("@AwardFloor", ParseGrantAmount(GetString(synopsis, "awardFloor")) is { } floor ? floor : DBNull.Value);
            command.Parameters.AddWithValue("@AwardCeiling", ParseGrantAmount(GetString(synopsis, "awardCeiling")) is { } ceiling ? ceiling : DBNull.Value);
            command.Parameters.AddWithValue("@CostSharing", GetBoolean(synopsis, "costSharing") is { } costSharing ? costSharing : DBNull.Value);
            command.Parameters.AddWithValue("@EligibleApplicantTypesJson", applicantTypes);
            command.Parameters.AddWithValue("@FundingInstrumentsJson", fundingInstruments);
            command.Parameters.AddWithValue("@FundingCategoriesJson", fundingCategories);
            command.Parameters.AddWithValue("@AssistanceListingsJson", assistanceListings);
            command.Parameters.AddWithValue("@DetailJson", detailJson);
            command.Parameters.AddWithValue("@SearchContentHash", searchContentHash);
            command.Parameters.AddWithValue("@DetailContentHash", detailContentHash);
            await command.ExecuteNonQueryAsync(cancellationToken);
            logger.LogDebug(
                "Persisted Grants.gov details for opportunity {OpportunityId} in {ElapsedMilliseconds} ms.",
                hit.Id,
                stopwatch.ElapsedMilliseconds);
        }
        catch (SqlException exception)
        {
            logger.LogError(
                exception,
                "Failed to persist Grants.gov details for opportunity {OpportunityId} after {ElapsedMilliseconds} ms.",
                hit.Id,
                stopwatch.ElapsedMilliseconds);
            throw;
        }
    }

    public async Task RecordGrantsGovSyncAsync(DateTime syncStartedUtc, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        logger.LogInformation("Recording successful Grants.gov sync and deactivating missing opportunities.");
        try
        {
            await using var connection = await OpenConnectionAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
            await ExecuteAsync(
                connection,
                transaction,
                "dbo.usp_GrantOpportunity_MarkMissingInactive",
                cancellationToken,
                ("@SyncStartedUtc", syncStartedUtc));
            await RecordSuccessfulSyncAsync(connection, transaction, "GRANTS_GOV_OPPORTUNITIES", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            logger.LogInformation("Recorded successful Grants.gov sync in {ElapsedMilliseconds} ms.", stopwatch.ElapsedMilliseconds);
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Failed to record successful Grants.gov sync after {ElapsedMilliseconds} ms.", stopwatch.ElapsedMilliseconds);
            throw;
        }
    }

    public async Task SaveScheduledOpportunitiesAsync(
        GetSamContractOpportunitiesResponse response,
        CancellationToken cancellationToken)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        logger.LogInformation("Starting scheduled opportunities database save for {RecordCount} records", response.OpportunitiesData.Count);
        await using var connection = await OpenConnectionAsync(cancellationToken);
        using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        foreach (var opportunity in response.OpportunitiesData)
        {
            if (string.IsNullOrWhiteSpace(opportunity.NoticeId))
            {
                throw new InvalidOperationException("SAM.gov returned an opportunity without a noticeId; the record cannot be persisted.");
            }

            await ExecuteAsync(connection, transaction, "dbo.usp_Opportunity_ScheduledUpsert", cancellationToken,
                ("@NoticeId", opportunity.NoticeId), ("@Title", opportunity.Title),
                ("@Agency", opportunity.FullParentPathName ?? opportunity.Department), ("@NoticeType", opportunity.Type),
                ("@PostedDate", ParseDateTime(opportunity.PostedDate)),
                ("@ResponseDeadline", ParseDateTime(opportunity.ResponseDeadline)),
                ("@NaicsCode", opportunity.NaicsCode), ("@SetAsideCode", opportunity.SetAsideCode),
                ("@Description", opportunity.Description), ("@UiLink", opportunity.UiLink));
            await ExecuteAsync(connection, transaction, "dbo.usp_OpportunityRaw_Upsert", cancellationToken,
                ("@NoticeId", opportunity.NoticeId),
                ("@JsonPayload", JsonSerializer.Serialize(opportunity, JsonOptions)));
        }

        await RecordSuccessfulSyncAsync(connection, transaction, "SAM_OPPORTUNITIES", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Committed scheduled opportunities database save for {RecordCount} records in {ElapsedMilliseconds} ms", response.OpportunitiesData.Count, stopwatch.ElapsedMilliseconds);
    }

    public async Task SaveScheduledSpendingAwardsAsync(
        PostUsaSpendingAwardsResponse response,
        CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await ExecuteAsync(connection, null, "dbo.usp_AiCompanyEvidence_Initialize", cancellationToken);
        using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        foreach (var result in response.Results)
        {
            var awardId = GetString(result, "Award ID");
            if (string.IsNullOrWhiteSpace(awardId))
            {
                throw new InvalidOperationException("USAspending.gov returned a result without its required Award ID.");
            }

            var generatedId = GetString(result, "generated_internal_id") ?? GetString(result, "internal_id") ?? awardId;
            await using var command = CreateCommand(connection, transaction, "dbo.usp_SpendingAward_ScheduledUpsert",
                ("@AwardId", awardId), ("@RecipientName", GetString(result, "Recipient Name")),
                ("@AwardingAgency", GetString(result, "Awarding Agency")),
                ("@AwardAmount", GetDecimal(result, "Award Amount") ?? GetDecimal(result, "Loan Value")),
                ("@SignedDate", ParseDateTime(GetString(result, "Base Obligation Date") ?? GetString(result, "Issued Date"))),
                ("@StartDate", ParseDateTime(GetString(result, "Start Date") ?? GetString(result, "Period of Performance Start Date"))),
                ("@EndDate", ParseDateTime(GetString(result, "End Date") ?? GetString(result, "Period of Performance Current End Date"))),
                ("@NaicsCode", GetString(result, "NAICS") ?? GetString(result, "NAICS Code")),
                ("@AwardDescription", GetString(result, "Description")),
                ("@AwardType", GetString(result, "Award Type") ?? GetString(result, "Contract Award Type")),
                ("@CFDANumber", GetString(result, "CFDA Number")),
                ("@SAINumber", GetString(result, "SAI Number")),
                ("@AssistanceListingsJson", GetJsonRaw(result, "Assistance Listings")),
                ("@PrimaryAssistanceListingJson", GetJsonRaw(result, "primary_assistance_listing")));
            var saved = await command.ExecuteScalarAsync(cancellationToken);
            var id = saved is Guid savedId
                ? savedId
                : throw new InvalidOperationException("Database did not return the saved spending award id.");
            await ExecuteAsync(connection, transaction, "dbo.usp_SpendingAwardRaw_ScheduledUpsert", cancellationToken,
                ("@AwardId", awardId), ("@GeneratedAwardId", generatedId),
                ("@JsonPayload", JsonSerializer.Serialize(result, JsonOptions)));
            if (!string.IsNullOrWhiteSpace(GetString(result, "Recipient UEI")))
                await ExecuteAsync(connection, transaction, "dbo.usp_SpendingAwardRecipient_ScheduledUpsert", cancellationToken,
                    ("@AwardId", id), ("@Uei", GetString(result, "Recipient UEI")),
                    ("@RecipientName", GetString(result, "Recipient Name")));
            else
                logger.LogWarning("Scheduled spending award {AwardId} has no recipient UEI; existing recipient details were retained.", id);
        }

        if (response.Results.Count > 0)
            await ExecuteAsync(connection, transaction, "dbo.usp_AiCompanyEvidence_RequestScan", cancellationToken);
        await RecordSuccessfulSyncAsync(connection, transaction, "USA_SPENDING", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task SaveScheduledContractAwardsAsync(
        GetSamContractAwardsResponse response,
        CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await ExecuteAsync(connection, null, "dbo.usp_AiCompanyEvidence_Initialize", cancellationToken);
        using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        foreach (var award in response.AwardSummary)
        {
            var contractId = BuildContractId(award);
            var contract = award.ContractId!;
            var details = award.AwardDetails;
            var vendor = details?.AwardeeData;
            var agency = award.CoreData?.FederalOrganization?.ContractingInformation?.ContractingDepartment?.Name;
            var competition = details?.CompetitionInformation;
            var naics = award.CoreData?.ProductOrServiceInformation?.PrincipalNaics?.FirstOrDefault()?.Code;
            await using var command = CreateCommand(connection, transaction, "dbo.usp_ContractAward_ScheduledUpsert",
                ("@ContractId", contractId), ("@Piid", contract.Piid),
                ("@VendorName", vendor?.AwardeeHeader?.LegalBusinessName ?? vendor?.AwardeeHeader?.AwardeeName),
                ("@VendorUei", vendor?.AwardeeUeiInformation?.UniqueEntityId), ("@AwardingAgency", agency),
                ("@AwardAmount", ParseDecimal(details?.Dollars?.ActionObligation)),
                ("@DateSigned", ParseDateTime(details?.Dates?.DateSigned)),
                ("@CurrentCompletionDate", ParseDateTime(details?.Dates?.CurrentCompletionDate)),
                ("@UltimateCompletionDate", ParseDateTime(details?.Dates?.UltimateCompletionDate)),
                ("@NaicsCode", naics),
                ("@SetAsideType", competition?.TypeOfSetAside?.Name ?? award.CoreData?.CompetitionInformation?.TypeOfSetAside?.Name),
                ("@ProductOrServiceName", award.CoreData?.ProductOrServiceInformation?.ProductOrService?.Name));
            var saved = await command.ExecuteScalarAsync(cancellationToken);
            var id = saved is Guid savedId
                ? savedId
                : throw new InvalidOperationException("Database did not return the saved contract award id.");
            await ExecuteAsync(connection, transaction, "dbo.usp_ContractAwardRaw_Upsert", cancellationToken,
                ("@ContractId", contractId), ("@JsonPayload", JsonSerializer.Serialize(award, JsonOptions)));
            if (!string.IsNullOrWhiteSpace(vendor?.AwardeeUeiInformation?.UniqueEntityId))
                await ExecuteAsync(connection, transaction, "dbo.usp_ContractAwardVendor_ScheduledUpsert", cancellationToken,
                    ("@AwardId", id), ("@Uei", vendor.AwardeeUeiInformation.UniqueEntityId),
                    ("@VendorName", vendor.AwardeeHeader?.LegalBusinessName ?? vendor.AwardeeHeader?.AwardeeName));
            else
                logger.LogWarning("Scheduled contract award {AwardId} has no vendor UEI; existing vendor details were retained.", id);
        }

        if (response.AwardSummary.Count > 0)
            await ExecuteAsync(connection, transaction, "dbo.usp_AiCompanyEvidence_RequestScan", cancellationToken);
        await RecordSuccessfulSyncAsync(connection, transaction, "SAM_CONTRACT_AWARDS", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task SaveOpportunitiesAsync(
        GetSamContractOpportunitiesResponse response,
        CancellationToken cancellationToken)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var storedProcedureCalls = 0;
        logger.LogInformation(
            "Starting database persistence for SAM.gov opportunities page at offset {Offset}: {RecordCount} records",
            response.Offset, response.OpportunitiesData.Count);
        var connectionTimer = System.Diagnostics.Stopwatch.StartNew();
        await using var connection = await OpenConnectionAsync(cancellationToken);
        logger.LogInformation("Opened SQL connection for opportunities persistence in {ElapsedMilliseconds} ms", connectionTimer.ElapsedMilliseconds);
        using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        foreach (var opportunity in response.OpportunitiesData)
        {
            if (string.IsNullOrWhiteSpace(opportunity.NoticeId))
            {
                throw new InvalidOperationException("SAM.gov returned an opportunity without a noticeId; the record cannot be persisted.");
            }

            var officeAddress = opportunity.OfficeAddress;
            var award = opportunity.Award;
            var awardee = award?.Awardee;
            var opportunityId = await UpsertOpportunityAsync(connection, transaction, opportunity, cancellationToken);
            storedProcedureCalls++;
            var payload = JsonSerializer.Serialize(opportunity, JsonOptions);
            await ExecuteAsync(connection, transaction,
                "dbo.usp_OpportunityRaw_Upsert",
                cancellationToken,
                ("@NoticeId", opportunity.NoticeId), ("@JsonPayload", payload));
            storedProcedureCalls++;

            await ExecuteAsync(connection, transaction,
                "dbo.usp_Opportunity_DeleteChildren",
                cancellationToken, ("@OpportunityId", opportunityId));
            storedProcedureCalls++;

            if (opportunity.PointOfContact is not null)
            {
                foreach (var contact in opportunity.PointOfContact)
                {
                    await ExecuteAsync(connection, transaction,
                        "dbo.usp_OpportunityContact_Insert",
                        cancellationToken,
                        ("@OpportunityId", opportunityId), ("@ContactType", contact.Type),
                        ("@FullName", contact.FullName), ("@Title", contact.Title), ("@Email", contact.Email),
                        ("@Phone", contact.Phone), ("@Fax", contact.Fax),
                        ("@AdditionalInfoJson", contact.AdditionalInfo is null ? null : JsonSerializer.Serialize(contact.AdditionalInfo, JsonOptions)));
                    storedProcedureCalls++;
                }
            }

            if (opportunity.PlaceOfPerformance is not null)
            {
                await InsertOpportunityLocationAsync(connection, transaction, opportunityId, "PlaceOfPerformance",
                    opportunity.PlaceOfPerformance.StreetAddress, opportunity.PlaceOfPerformance.StreetAddress2,
                    opportunity.PlaceOfPerformance.City?.Name, opportunity.PlaceOfPerformance.City?.Code,
                    opportunity.PlaceOfPerformance.State?.Code, opportunity.PlaceOfPerformance.State?.Name,
                    opportunity.PlaceOfPerformance.Zip, opportunity.PlaceOfPerformance.Country?.Code,
                    opportunity.PlaceOfPerformance.Country?.Name, cancellationToken);
                storedProcedureCalls++;
            }

            if (awardee?.Location is not null)
            {
                await InsertOpportunityLocationAsync(connection, transaction, opportunityId, "Awardee",
                    awardee.Location.StreetAddress, awardee.Location.StreetAddress2,
                    awardee.Location.City?.Name, awardee.Location.City?.Code,
                    awardee.Location.State?.Code, awardee.Location.State?.Name,
                    awardee.Location.Zip, awardee.Location.Country?.Code,
                    awardee.Location.Country?.Name, cancellationToken);
                storedProcedureCalls++;
            }

            if (officeAddress is not null)
            {
                await InsertOpportunityLocationAsync(connection, transaction, opportunityId, "Office",
                    null, null, officeAddress.City, null, officeAddress.State, officeAddress.State,
                    officeAddress.ZipCode ?? officeAddress.Zip, officeAddress.CountryCode, officeAddress.CountryCode,
                    cancellationToken);
                storedProcedureCalls++;
            }

            if (opportunity.ResourceLinks is not null)
            {
                foreach (var resourceLink in opportunity.ResourceLinks)
                {
                    var name = Uri.TryCreate(resourceLink, UriKind.Absolute, out var uri)
                        ? Path.GetFileName(uri.LocalPath)
                        : resourceLink;
                    await ExecuteAsync(connection, transaction,
                        "dbo.usp_OpportunityAttachment_Insert",
                        cancellationToken,
                        ("@OpportunityId", opportunityId), ("@AttachmentName", name), ("@AttachmentUrl", resourceLink));
                    storedProcedureCalls++;
                }
            }
        }

        await RecordSuccessfulSyncAsync(connection, transaction, "SAM_OPPORTUNITIES", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation(
            "Committed SAM.gov opportunities page at offset {Offset}: {RecordCount} records, {StoredProcedureCalls} stored-procedure calls, in {ElapsedMilliseconds} ms",
            response.Offset, response.OpportunitiesData.Count, storedProcedureCalls + 1, stopwatch.ElapsedMilliseconds);
    }

    public async Task SaveContractAwardsAsync(
        GetSamContractAwardsResponse response,
        CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await ExecuteAsync(connection, null, "dbo.usp_AiCompanyEvidence_Initialize", cancellationToken);
        using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        foreach (var award in response.AwardSummary)
        {
            var contractId = BuildContractId(award);
            var id = await UpsertContractAwardAsync(connection, transaction, contractId, award, cancellationToken);
            var payload = JsonSerializer.Serialize(award, JsonOptions);
            await ExecuteAsync(connection, transaction,
                "dbo.usp_ContractAwardRaw_Upsert",
                cancellationToken, ("@ContractId", contractId), ("@JsonPayload", payload));

            await SaveContractAwardChildrenAsync(connection, transaction, id, award, cancellationToken);
        }

        if (response.AwardSummary.Count > 0)
            await ExecuteAsync(connection, transaction, "dbo.usp_AiCompanyEvidence_RequestScan", cancellationToken);
        await RecordSuccessfulSyncAsync(connection, transaction, "SAM_CONTRACT_AWARDS", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task SaveSpendingAwardsAsync(
        PostUsaSpendingAwardsResponse response,
        CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await ExecuteAsync(connection, null, "dbo.usp_AiCompanyEvidence_Initialize", cancellationToken);
        using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        foreach (var result in response.Results)
        {
            var generatedId = GetString(result, "generated_internal_id") ?? GetString(result, "internal_id");
            if (string.IsNullOrWhiteSpace(generatedId))
            {
                throw new InvalidOperationException("USAspending.gov returned a result without its required internal_id.");
            }

            var awardId = GetString(result, "Award ID");
            var id = await UpsertSpendingAwardAsync(connection, transaction, generatedId, result, cancellationToken);
            await ExecuteAsync(connection, transaction,
                "dbo.usp_SpendingAwardRaw_Upsert",
                cancellationToken,
                ("@AwardId", awardId), ("@GeneratedAwardId", generatedId),
                ("@JsonPayload", JsonSerializer.Serialize(result, JsonOptions)));

            await SaveSpendingAwardChildrenAsync(connection, transaction, id, result, cancellationToken);
        }

        if (response.Results.Count > 0)
            await ExecuteAsync(connection, transaction, "dbo.usp_AiCompanyEvidence_RequestScan", cancellationToken);
        await RecordSuccessfulSyncAsync(connection, transaction, "USA_SPENDING", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<bool> QueueChangedCompanyEvidenceAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = CreateCommand(connection, null, "dbo.usp_AiCompanyEvidence_QueueChanges");
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is bool hasMore
            ? hasMore
            : throw new InvalidOperationException("The company evidence scan returned an unexpected result.");
    }

    private static Task RecordSuccessfulSyncAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        string sourceName,
        CancellationToken cancellationToken) =>
        ExecuteAsync(connection, transaction, "dbo.usp_DataSyncState_RecordSuccess",
            cancellationToken, ("@SourceName", sourceName));

    private async Task<SqlConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection to enable database persistence.");
        }

        var stopwatch = Stopwatch.StartNew();
        logger.LogDebug("Opening SQL connection for data ingestion.");
        var connection = new SqlConnection(connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            logger.LogDebug("Opened SQL connection for data ingestion in {ElapsedMilliseconds} ms.", stopwatch.ElapsedMilliseconds);
            return connection;
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Failed to open SQL connection for data ingestion after {ElapsedMilliseconds} ms.", stopwatch.ElapsedMilliseconds);
            await connection.DisposeAsync();
            throw;
        }
        catch (OperationCanceledException)
        {
            logger.LogDebug("SQL connection opening was canceled after {ElapsedMilliseconds} ms.", stopwatch.ElapsedMilliseconds);
            await connection.DisposeAsync();
            throw;
        }
    }

    private static async Task<Guid> UpsertOpportunityAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        SamContractOpportunity opportunity,
        CancellationToken cancellationToken)
    {
        var responseDeadline = ParseDateTime(opportunity.ResponseDeadline);
        var award = opportunity.Award;
        await using var command = CreateCommand(connection, transaction, "dbo.usp_Opportunity_Upsert",
            ("@NoticeId", opportunity.NoticeId),
            ("@SolicitationNumber", opportunity.SolicitationNumber), ("@Title", opportunity.Title),
            ("@NoticeType", opportunity.Type), ("@BaseType", opportunity.BaseType),
            ("@PostedDate", ParseDateTime(opportunity.PostedDate)), ("@ResponseDeadline", responseDeadline),
            ("@ArchiveDate", ParseDateTime(opportunity.ArchiveDate)),
            ("@SetAsideCode", opportunity.SetAsideCode),
            ("@SetAsideDescription", opportunity.TypeOfSetAsideDescription ?? opportunity.SetAside),
            ("@NaicsCode", opportunity.NaicsCode), ("@ClassificationCode", opportunity.ClassificationCode),
            ("@Description", opportunity.Description), ("@UiLink", opportunity.UiLink),
            ("@AdditionalInfoLink", opportunity.AdditionalInfoLink),
            ("@AgencyHierarchy", opportunity.FullParentPathName ?? opportunity.Department),
            ("@AgencyCodeHierarchy", opportunity.FullParentPathCode), ("@SubTier", opportunity.SubTier),
            ("@Office", opportunity.Office), ("@Active", opportunity.Active),
            ("@OrganizationType", opportunity.OrganizationType), ("@AwardDate", award?.Date),
            ("@AwardNumber", award?.Number), ("@AwardAmount", award?.Amount),
            ("@AwardeeName", award?.Awardee?.Name), ("@AwardeeUei", award?.Awardee?.UeiSam),
            ("@OfficeCity", opportunity.OfficeAddress?.City), ("@OfficeState", opportunity.OfficeAddress?.State),
            ("@OfficeZipCode", opportunity.OfficeAddress?.ZipCode ?? opportunity.OfficeAddress?.Zip),
            ("@OfficeCountryCode", opportunity.OfficeAddress?.CountryCode));
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is Guid id ? id : throw new InvalidOperationException("Database did not return the saved opportunity id.");
    }

    private static async Task InsertOpportunityLocationAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        Guid opportunityId,
        string locationType,
        string? street1,
        string? street2,
        string? city,
        string? cityCode,
        string? stateCode,
        string? stateName,
        string? zipCode,
        string? countryCode,
        string? countryName,
        CancellationToken cancellationToken)
    {
        await ExecuteAsync(connection, transaction,
            "dbo.usp_OpportunityLocation_Insert",
            cancellationToken,
            ("@OpportunityId", opportunityId), ("@LocationType", locationType), ("@Street1", street1),
            ("@Street2", street2), ("@City", city), ("@CityCode", cityCode),
            ("@StateCode", stateCode), ("@StateName", stateName), ("@ZipCode", zipCode),
            ("@CountryCode", countryCode), ("@CountryName", countryName));
    }

    private static string BuildContractId(SamContractAwardSummary award)
    {
        var contract = award.ContractId;
        if (contract is null || string.IsNullOrWhiteSpace(contract.Piid))
        {
            throw new InvalidOperationException("SAM.gov returned a contract award without contractId.piid; the record cannot be persisted.");
        }

        return string.Join("|", contract.Subtier?.Code, contract.Piid, contract.ModificationNumber, contract.TransactionNumber);
    }

    private static async Task<Guid> UpsertContractAwardAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        string contractId,
        SamContractAwardSummary award,
        CancellationToken cancellationToken)
    {
        var id = award.ContractId!;
        var core = award.CoreData;
        var details = award.AwardDetails;
        var dollars = details?.Dollars;
        var dates = details?.Dates;
        var contractType = core?.AwardOrIdvType?.Name;
        var awardType = core?.AwardOrIdv;
        var competition = details?.CompetitionInformation ?? (SamContractAwardDetailedCompetitionInformation?)null;
        var setAside = competition?.TypeOfSetAside?.Name ?? core?.CompetitionInformation?.TypeOfSetAside?.Name;
        var extent = competition?.ExtentCompeted?.Name ?? core?.CompetitionInformation?.ExtentCompeted?.Name;
        var naics = core?.ProductOrServiceInformation?.PrincipalNaics?.FirstOrDefault()?.Code;
        var product = core?.ProductOrServiceInformation?.ProductOrService;
        var obligation = ParseDecimal(dollars?.ActionObligation);
        var potentialValue = ParseDecimal(dollars?.BaseAndExercisedOptionsValue);
        var allOptionsValue = ParseDecimal(dollars?.BaseAndAllOptionsValue);

        var contracting = core?.FederalOrganization?.ContractingInformation;
        var awardeeData = details?.AwardeeData;
        var awardeeHeader = awardeeData?.AwardeeHeader;
        var uei = awardeeData?.AwardeeUeiInformation;
        await using var command = CreateCommand(connection, transaction, "dbo.usp_ContractAward_Upsert",
            ("@ContractId", contractId), ("@Piid", id.Piid), ("@ReferencedIdvPiid", id.ReferencedIdvPiid),
            ("@AwardType", awardType), ("@ContractType", contractType), ("@SolicitationId", core?.SolicitationId),
            ("@AwardAmount", obligation), ("@PotentialValue", potentialValue), ("@BaseAndAllOptionsValue", allOptionsValue),
            ("@DateSigned", ParseDateTime(dates?.DateSigned)), ("@EffectiveDate", ParseDateTime(dates?.PeriodOfPerformanceStartDate)),
            ("@CurrentCompletionDate", ParseDateTime(dates?.CurrentCompletionDate)),
            ("@UltimateCompletionDate", ParseDateTime(dates?.UltimateCompletionDate)),
            ("@NaicsCode", naics), ("@PscCode", product?.Code), ("@SetAsideType", setAside),
            ("@ExtentCompeted", extent), ("@SubtierCode", id.Subtier?.Code),
            ("@SubtierName", id.Subtier?.Name), ("@ModificationNumber", id.ModificationNumber),
            ("@TransactionNumber", id.TransactionNumber), ("@SolicitationDate", ParseDateTime(core?.SolicitationDate)),
            ("@CoreVersionId", core?.CoreVersionId), ("@ProductOrServiceName", product?.Name),
            ("@AwardeeName", awardeeHeader?.LegalBusinessName ?? awardeeHeader?.AwardeeName),
            ("@AwardeeUei", uei?.UniqueEntityId), ("@AwardeeCageCode", uei?.CageCode));
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is Guid awardId ? awardId : throw new InvalidOperationException("Database did not return the saved contract award id.");
    }

    private static async Task SaveContractAwardChildrenAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        Guid awardId,
        SamContractAwardSummary award,
        CancellationToken cancellationToken)
    {
        await ExecuteAsync(connection, transaction,
            "dbo.usp_ContractAward_DeleteChildren",
            cancellationToken, ("@AwardId", awardId));

        var federal = award.CoreData?.FederalOrganization;
        var contracting = federal?.ContractingInformation;
        var funding = federal?.FundingInformation;
        if (contracting is not null || funding is not null)
        {
            await ExecuteAsync(connection, transaction,
                "dbo.usp_ContractAwardOrganization_Insert",
                cancellationToken,
                ("@AwardId", awardId), ("@AwardingAgency", contracting?.ContractingDepartment?.Name),
                ("@AwardingSubAgency", contracting?.ContractingSubtier?.Name), ("@FundingAgency", funding?.FundingDepartment?.Name),
                ("@FundingSubAgency", funding?.FundingSubtier?.Name), ("@ContractingOffice", contracting?.ContractingOffice?.Name),
                ("@ContractingDepartmentCode", contracting?.ContractingDepartment?.Code),
                ("@ContractingSubAgencyCode", contracting?.ContractingSubtier?.Code),
                ("@ContractingOfficeCode", contracting?.ContractingOffice?.Code),
                ("@FundingDepartmentCode", funding?.FundingDepartment?.Code),
                ("@FundingSubAgencyCode", funding?.FundingSubtier?.Code), ("@FundingOfficeCode", funding?.FundingOffice?.Code));
        }

        var competition = award.AwardDetails?.CompetitionInformation;
        if (competition is not null)
        {
            await ExecuteAsync(connection, transaction,
                "dbo.usp_ContractAwardCompetition_Insert",
                cancellationToken,
                ("@AwardId", awardId), ("@ExtentCompeted", competition.ExtentCompeted?.Name),
                ("@NumberOfOffers", ParseInt(competition.NumberOfOffersReceived ?? competition.IdvNumberOfOffersReceived)),
                ("@SolicitedSourceCount", null), ("@SetAsideType", competition.TypeOfSetAside?.Name ?? competition.IdvTypeOfSetAside?.Name),
                ("@SolicitationProcedures", competition.SolicitationProcedures?.Name),
                ("@SourceSelectionProcess", competition.SourceSelectionProcess?.Name));
        }

        var vendor = award.AwardDetails?.AwardeeData;
        if (vendor is null || (vendor.AwardeeHeader is null && vendor.AwardeeUeiInformation is null && vendor.AwardeeLocation is null))
        {
            return;
        }

        var vendorId = Guid.NewGuid();
        var header = vendor.AwardeeHeader;
        var uei = vendor.AwardeeUeiInformation;
        await ExecuteAsync(connection, transaction,
            "dbo.usp_ContractAwardVendor_Insert",
            cancellationToken,
            ("@VendorId", vendorId), ("@AwardId", awardId), ("@Uei", uei?.UniqueEntityId),
            ("@CageCode", uei?.CageCode), ("@VendorName", header?.LegalBusinessName ?? header?.AwardeeName),
            ("@ParentVendorName", uei?.AwardeeUltimateParentName ?? uei?.AwardeeImmediateParentName),
            ("@AlternateName", header?.AwardeeAlternateName), ("@ImmediateParentUei", uei?.AwardeeImmediateParentUei),
            ("@UltimateParentUei", uei?.AwardeeUltimateParentUniqueEntityId));

        var location = vendor.AwardeeLocation;
        if (location is not null)
        {
            await ExecuteAsync(connection, transaction,
                "dbo.usp_ContractAwardVendorLocation_Insert",
                cancellationToken,
                ("@VendorId", vendorId), ("@StreetAddress1", location.StreetAddress1), ("@StreetAddress2", location.StreetAddress2),
                ("@City", location.City), ("@StateCode", location.State?.Code), ("@StateName", location.State?.Name),
                ("@CountryCode", location.Country?.Code), ("@CountryName", location.Country?.Name), ("@ZipCode", location.Zip),
                ("@CongressionalDistrict", location.CongressionalDistrict), ("@PhoneNumber", location.PhoneNumber),
                ("@FaxNumber", location.FaxNumber));
        }
    }

    private static async Task<Guid> UpsertSpendingAwardAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        string generatedId,
        IReadOnlyDictionary<string, JsonElement> result,
        CancellationToken cancellationToken)
    {
        var amount = GetDecimal(result, "Award Amount");
        var totalOutlays = GetDecimal(result, "Total Outlays");
        await using var command = CreateCommand(connection, transaction, "dbo.usp_SpendingAward_Upsert",
            ("@GeneratedAwardId", generatedId), ("@AwardId", GetString(result, "Award ID")),
            ("@AwardType", GetString(result, "Award Type") ?? GetString(result, "Contract Award Type")),
            ("@AwardAmount", amount), ("@PotentialAwardAmount", GetDecimal(result, "Loan Value")),
            ("@ContractDescription", GetString(result, "Description")),
            ("@SignedDate", ParseDateTime(GetString(result, "Base Obligation Date"))),
            ("@StartDate", ParseDateTime(GetString(result, "Start Date") ?? GetString(result, "Period of Performance Start Date"))),
            ("@EndDate", ParseDateTime(GetString(result, "End Date") ?? GetString(result, "Period of Performance Current End Date"))),
            ("@NaicsCode", GetString(result, "NAICS") ?? GetString(result, "NAICS Code")),
            ("@NaicsDescription", null), ("@PscCode", GetString(result, "PSC") ?? GetString(result, "PSC Code")),
            ("@TotalOutlays", totalOutlays), ("@BaseObligationDate", ParseDateTime(GetString(result, "Base Obligation Date"))),
            ("@LastModifiedDate", ParseDateTime(GetString(result, "Last Modified Date"))),
            ("@AwardingAgencyCode", GetString(result, "Awarding Agency Code")),
            ("@AwardingAgency", GetString(result, "Awarding Agency")),
            ("@AwardingSubAgencyCode", GetString(result, "Awarding Sub Agency Code")),
            ("@AwardingSubAgency", GetString(result, "Awarding Sub Agency")),
            ("@FundingAgencyCode", GetString(result, "Funding Agency Code")),
            ("@FundingAgency", GetString(result, "Funding Agency")),
            ("@FundingSubAgencyCode", GetString(result, "Funding Sub Agency Code")),
            ("@FundingSubAgency", GetString(result, "Funding Sub Agency")),
            ("@PlaceOfPerformanceCityCode", GetString(result, "Place of Performance City Code")),
            ("@PlaceOfPerformanceStateCode", GetString(result, "Place of Performance State Code")),
            ("@PlaceOfPerformanceCountryCode", GetString(result, "Place of Performance Country Code")),
            ("@PlaceOfPerformanceZip5", GetString(result, "Place of Performance Zip5")),
            ("@Covid19Obligations", GetDecimal(result, "COVID-19 Obligations")),
            ("@Covid19Outlays", GetDecimal(result, "COVID-19 Outlays")),
            ("@InfrastructureObligations", GetDecimal(result, "Infrastructure Obligations")),
            ("@InfrastructureOutlays", GetDecimal(result, "Infrastructure Outlays")),
            ("@CFDANumber", GetString(result, "CFDA Number")),
            ("@SAINumber", GetString(result, "SAI Number")),
            ("@AssistanceListingsJson", GetJsonRaw(result, "Assistance Listings")),
            ("@PrimaryAssistanceListingJson", GetJsonRaw(result, "primary_assistance_listing")));
        var savedId = await command.ExecuteScalarAsync(cancellationToken);
        return savedId is Guid id ? id : throw new InvalidOperationException("Database did not return the saved spending award id.");
    }

    private static async Task SaveSpendingAwardChildrenAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        Guid awardId,
        IReadOnlyDictionary<string, JsonElement> result,
        CancellationToken cancellationToken)
    {
        await ExecuteAsync(connection, transaction,
            "dbo.usp_SpendingAward_DeleteChildren",
            cancellationToken, ("@AwardId", awardId));

        var recipientName = GetString(result, "Recipient Name") ?? GetString(result, "Sub-Awardee Name");
        var uei = GetString(result, "Recipient UEI") ?? GetString(result, "Sub-Recipient UEI");
        var recipientId = GetString(result, "recipient_id") ?? GetString(result, "sub_award_recipient_id");
        var duns = GetString(result, "Recipient DUNS Number");
        if (recipientName is not null || uei is not null || recipientId is not null || duns is not null)
        {
            var recipientRecordId = Guid.NewGuid();
            await ExecuteAsync(connection, transaction,
                "dbo.usp_SpendingAwardRecipient_Insert",
                cancellationToken,
                ("@RecipientId", recipientRecordId), ("@AwardId", awardId), ("@RecipientName", recipientName),
                ("@Uei", uei), ("@ParentRecipient", GetString(result, "Prime Recipient Name")),
                ("@ExternalRecipientId", recipientId), ("@DunsNumber", duns));

            if (TryGetObject(result, "Recipient Location", out var location))
            {
                await ExecuteAsync(connection, transaction,
                    "dbo.usp_SpendingAwardRecipientLocation_Insert",
                    cancellationToken,
                    ("@RecipientId", recipientRecordId), ("@Address1", GetString(location, "address_line1") ?? GetString(location, "address_line_1")),
                    ("@Address2", GetString(location, "address_line2") ?? GetString(location, "address_line_2")),
                    ("@City", GetString(location, "city_name") ?? GetString(location, "city")),
                    ("@StateCode", GetString(location, "state_code") ?? GetString(location, "state")),
                    ("@ZipCode", GetString(location, "zip5") ?? GetString(location, "zip")),
                    ("@Country", GetString(location, "country_name") ?? GetString(location, "country_code") ?? GetString(location, "country")));
            }
        }

        var agencyColumns = new[]
        {
            GetString(result, "Awarding Agency"), GetString(result, "Awarding Sub Agency"),
            GetString(result, "Funding Agency"), GetString(result, "Funding Sub Agency")
        };
        if (agencyColumns.Any(value => value is not null))
        {
            await ExecuteAsync(connection, transaction,
                "dbo.usp_SpendingAwardAgency_Insert",
                cancellationToken,
                ("@AwardId", awardId), ("@AwardingAgency", agencyColumns[0]), ("@AwardingSubAgency", agencyColumns[1]),
                ("@FundingAgency", agencyColumns[2]), ("@FundingSubAgency", agencyColumns[3]),
                ("@AwardingAgencyCode", GetString(result, "Awarding Agency Code")),
                ("@AwardingSubAgencyCode", GetString(result, "Awarding Sub Agency Code")),
                ("@FundingAgencyCode", GetString(result, "Funding Agency Code")),
                ("@FundingSubAgencyCode", GetString(result, "Funding Sub Agency Code")));
        }
    }

    private static SqlCommand CreateCommand(
        SqlConnection connection,
        SqlTransaction? transaction,
        string procedureName,
        params (string Name, object? Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandTimeout = 120;
        command.CommandType = System.Data.CommandType.StoredProcedure;
        command.CommandText = procedureName;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        return command;
    }

    private static async Task ExecuteAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object? Value)[] parameters)
    {
        await using var command = CreateCommand(connection, transaction, sql, parameters);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static string? GetString(IReadOnlyDictionary<string, JsonElement> values, string key)
    {
        return values.TryGetValue(key, out var value) ? JsonElementToString(value) : null;
    }

    private static string? GetJsonRaw(IReadOnlyDictionary<string, JsonElement> values, string key) =>
        values.TryGetValue(key, out var value) && value.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined)
            ? value.GetRawText()
            : null;

    private static string? GetString(JsonElement value, string key)
    {
        return value.ValueKind == JsonValueKind.Object && value.TryGetProperty(key, out var property)
            ? JsonElementToString(property)
            : null;
    }

    private static string? GetString(JsonElement value) => JsonElementToString(value);

    private static JsonElement GetObject(JsonElement value, string key) =>
        value.ValueKind == JsonValueKind.Object
        && value.TryGetProperty(key, out var property)
        && property.ValueKind == JsonValueKind.Object
            ? property
            : default;

    private static string GetJsonProperty(JsonElement value, string key) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(key, out var property)
            ? property.GetRawText()
            : "[]";

    private static string CanonicalizeJson(JsonElement value)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            WriteCanonicalJson(value, writer);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static void WriteCanonicalJson(JsonElement value, Utf8JsonWriter writer)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in value.EnumerateObject().OrderBy(property => property.Name, StringComparer.Ordinal))
                {
                    writer.WritePropertyName(property.Name);
                    WriteCanonicalJson(property.Value, writer);
                }

                writer.WriteEndObject();
                break;
            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in value.EnumerateArray())
                {
                    WriteCanonicalJson(item, writer);
                }

                writer.WriteEndArray();
                break;
            default:
                value.WriteTo(writer);
                break;
        }
    }

    private static bool? GetBoolean(JsonElement value, string key)
    {
        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(key, out var property))
        {
            return null;
        }

        return property.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null
        };
    }

    private static bool TryGetObject(IReadOnlyDictionary<string, JsonElement> values, string key, out JsonElement value)
    {
        if (values.TryGetValue(key, out value) && value.ValueKind == JsonValueKind.Object)
        {
            return true;
        }

        value = default;
        return false;
    }

    private static string? JsonElementToString(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString(),
        JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => value.GetRawText(),
        JsonValueKind.Null or JsonValueKind.Undefined => null,
        _ => value.GetRawText()
    };

    private static decimal? GetDecimal(IReadOnlyDictionary<string, JsonElement> values, string key)
    {
        if (!values.TryGetValue(key, out var value))
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number)
            ? number
            : decimal.TryParse(JsonElementToString(value), NumberStyles.Number, CultureInfo.InvariantCulture, out number)
                ? number
                : null;
    }

    private static decimal? ParseDecimal(string? value) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result) ? result : null;

    private static decimal? ParseGrantAmount(string? value) =>
        decimal.TryParse(value, NumberStyles.Currency, CultureInfo.InvariantCulture, out var result) ? result : null;

    private static int? ParseInt(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : null;

    private static DateTime? ParseDateTime(string? value) =>
        DateTime.TryParse(value, CultureInfo.InvariantCulture,
            DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var result) ? result : null;
}
