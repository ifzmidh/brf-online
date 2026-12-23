using BrfOnline.Auth;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Services.Brf;
using BrfOnline.Validation;
using Microsoft.JSInterop;

namespace BrfOnline.Tests;

public class ValidatorAndMockApiTests
{
    private sealed class StubJsRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
            => ValueTask.FromResult(default(TValue)!);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
            => ValueTask.FromResult(default(TValue)!);
    }

    [Fact]
    public void DraftValidator_RequiresOnlyTitle_AndRejectsNegativeBudget()
    {
        var validator = new BrfDraftValidator();
        var invalid = new Brf { Title = "", Estimation = new Estimation { AvailableBudget = -100 } };
        var res = validator.Validate(invalid);

        Assert.False(res.IsValid);
        Assert.Contains(res.Errors, e => e.PropertyName == nameof(Brf.Title));
        Assert.Contains(res.Errors, e => e.PropertyName.Contains("AvailableBudget"));

        var valid = new Brf { Title = "Usulan Baru", Estimation = new Estimation { AvailableBudget = 0 } };
        Assert.True(validator.Validate(valid).IsValid);
    }

    [Fact]
    public void FinalValidator_RejectsLowerOwnerLevel_AndMissingYesNoRemark()
    {
        var validator = new BrfFinalValidator();
        var brf = new Brf
        {
            Title = "Test",
            RequestType = "New Application",
            Department = "PROD",
            Facilitator = "Rina Kusuma",
            FillDate = DateOnly.FromDateTime(DateTime.Today),
            Description = new BrfDescription
            {
                Owner = new DocumentOwner { Name = "Budi", Level = "Staff" }
            },
            SupportingData = [new YesNoItem { Key = "sd_1", Answer = true, Remark = "" }]
        };

        var res = validator.Validate(brf);
        Assert.False(res.IsValid);
        Assert.Contains(res.Errors, e => e.PropertyName.Contains("Owner.Level"));
        Assert.Contains(res.Errors, e => e.PropertyName.Contains("SupportingData[0].Remark"));
    }

    [Fact]
    public async Task MockApiClient_FiltersByPermission_AndEnforcesDraftEditAndFinalize()
    {
        var auth = new MockAuthenticationStateProvider(new StubJsRuntime());
        await auth.SwitchUserAsync("pemohon-prod"); // Andi Wijaya (PROD)

        var api = new MockBrfApiClient(new HttpClient(), auth);

        // Pemohon hanya melihat miliknya sendiri
        var ownList = await api.GetBrfsAsync(new BrfListQuery { PageSize = 50 });
        Assert.True(ownList.IsSuccess);
        Assert.All(ownList.Data!.Items, b => Assert.Equal("Andi Wijaya", b.FilledBy));

        // Pemohon tidak bisa edit dokumen Final (409)
        var finalId = Guid.Parse("11111111-1111-1111-1111-111111111103");
        var editFinal = await api.UpdateBrfAsync(finalId, new Brf { Title = "Ubah" });
        Assert.False(editFinal.IsSuccess);
        Assert.Equal(409, editFinal.StatusCode);

        // Pemohon tidak bisa akses dokumen milik Pemohon lain (403)
        var otherId = Guid.Parse("11111111-1111-1111-1111-111111111102");
        var readOther = await api.GetBrfAsync(otherId);
        Assert.False(readOther.IsSuccess);
        Assert.Equal(403, readOther.StatusCode);

        // Business Solution melihat semua dokumen
        await auth.SwitchUserAsync("bs-rina");
        var allList = await api.GetBrfsAsync(new BrfListQuery { PageSize = 50 });
        Assert.True(allList.IsSuccess);
        Assert.True(allList.Data!.TotalCount >= 5);
    }

    [Fact]
    public async Task MockApiClient_Finalize_Returns422WhenIncomplete_AndIssuesDocNumberWhenValid()
    {
        var auth = new MockAuthenticationStateProvider(new StubJsRuntime());
        await auth.SwitchUserAsync("pemohon-prod");
        var api = new MockBrfApiClient(new HttpClient(), auth);

        // Draft belum lengkap -> 422 dengan ValidationErrors
        var incompleteDraftId = Guid.Parse("11111111-1111-1111-1111-111111111105");
        var failFin = await api.FinalizeBrfAsync(incompleteDraftId);
        Assert.False(failFin.IsSuccess);
        Assert.Equal(422, failFin.StatusCode);
        Assert.NotEmpty(failFin.ValidationErrors);

        // Buat Draft lengkap lalu finalisasi -> nomor terbit & status menjadi Final
        var complete = new Brf
        {
            Title = "BRF Lengkap Untuk Finalisasi",
            RequestType = "New Application",
            Department = "PROD",
            Facilitator = "IT Business Relation SHU",
            FillDate = DateOnly.FromDateTime(DateTime.Today),
            Description = new BrfDescription
            {
                BusinessNeed = "Need",
                BusinessValue = "Value",
                PainPointAndOpportunity = "Pain",
                ImpactIfNotFulfilled = "Impact",
                Owner = new DocumentOwner { Name = "Pak Teguh", Level = "Manager" },
                Pic = new PersonInCharge { Name = "Andi", Email = "andi@test.com", Phone = "08123" },
                ProposedTarget = "Web App",
                BusinessProcessIds = ["RASCI-01"],
                AlignedWithRkWpb = new AlignedWithRkWpb { Answer = false, Remark = "-" },
                SystemScope = "Subholding Upstream",
                UsageFrequency = "Daily"
            },
            CrossFunction = new CrossFunction { UserCountRange = "10-50" },
            Estimation = new Estimation { TargetQuarter = 2, TargetYear = DateTime.Today.Year, AvailableBudget = 100000000m }
        };

        var created = await api.CreateBrfAsync(complete);
        Assert.True(created.IsSuccess);

        var finalized = await api.FinalizeBrfAsync(created.Data!.Id);
        Assert.True(finalized.IsSuccess);
        Assert.Equal(BrfStatus.Final, finalized.Data!.Status);
        Assert.StartsWith($"BRF/{DateTime.Today.Year}/", finalized.Data.DocumentNumber);

        var pdfRes = await api.GetPdfAsync(finalized.Data.Id);
        Assert.True(pdfRes.IsSuccess);
        var pdfText = System.Text.Encoding.ASCII.GetString(pdfRes.Data!);
        Assert.StartsWith("%PDF-1.4", pdfText);
        Assert.Contains(finalized.Data.DocumentNumber!, pdfText);
        Assert.Contains("3. DATA PENDUKUNG", pdfText);
        Assert.Contains("4. ANALISA KEBUTUHAN BISNIS", pdfText);
        Assert.Contains("5. KETERKAITAN ANTARFUNGSI", pdfText);
    }

    [Fact]
    public async Task MockApiClient_SaveConclusion_TransitionsFinalToReviewed_AndEnforcesPermissions()
    {
        var auth = new MockAuthenticationStateProvider(new StubJsRuntime());
        var api = new MockBrfApiClient(new HttpClient(), auth);

        var finalBrfId = Guid.Parse("11111111-1111-1111-1111-111111111103");
        var draftBrfId = Guid.Parse("11111111-1111-1111-1111-111111111105");
        var conclusion = new Conclusion
        {
            Category = "Integration",
            CategoryNote = "Integrasi API",
            Recommendation = "Lanjutkan ke penilaian"
        };

        // Pemohon tidak boleh mengisi kesimpulan (403)
        await auth.SwitchUserAsync("pemohon-prod");
        var pemohonRes = await api.SaveConclusionAsync(finalBrfId, conclusion);
        Assert.False(pemohonRes.IsSuccess);
        Assert.Equal(403, pemohonRes.StatusCode);

        // Business Solution tidak boleh mengulas Draft (409)
        await auth.SwitchUserAsync("bs-rina");
        var draftRes = await api.SaveConclusionAsync(draftBrfId, conclusion);
        Assert.False(draftRes.IsSuccess);
        Assert.Equal(409, draftRes.StatusCode);

        // Business Solution mengulas Final -> status menjadi Reviewed
        var okRes = await api.SaveConclusionAsync(finalBrfId, conclusion);
        Assert.True(okRes.IsSuccess);
        Assert.Equal(BrfStatus.Reviewed, okRes.Data!.Status);
        Assert.Equal("Integration", okRes.Data.Conclusion.Category);
    }

    [Fact]
    public async Task MockAuthProvider_StartsUnauthenticated_AndSupportsLoginAndLogout()
    {
        var auth = new MockAuthenticationStateProvider(new StubJsRuntime());

        var initialState = await auth.GetAuthenticationStateAsync();
        Assert.False(auth.IsAuthenticated);
        Assert.False(initialState.User.Identity?.IsAuthenticated ?? false);

        var api = new MockBrfApiClient(new HttpClient(), auth);
        var unauthSummary = await api.GetDashboardSummaryAsync();
        Assert.False(unauthSummary.IsSuccess);
        Assert.Equal(401, unauthSummary.StatusCode);

        await auth.SwitchUserAsync("admin-1");
        var loggedInState = await auth.GetAuthenticationStateAsync();
        Assert.True(auth.IsAuthenticated);
        Assert.True(loggedInState.User.Identity?.IsAuthenticated ?? false);

        var authSummary = await api.GetDashboardSummaryAsync();
        Assert.True(authSummary.IsSuccess);

        await auth.LogoutAsync();
        var loggedOutState = await auth.GetAuthenticationStateAsync();
        Assert.False(auth.IsAuthenticated);
        Assert.False(loggedOutState.User.Identity?.IsAuthenticated ?? false);
    }

    [Fact]
    public void AppRoutes_IsSafeLocalReturnUrl_RejectsExternalAndLoginUrls()
    {
        Assert.True(BrfOnline.Routing.AppRoutes.IsSafeLocalReturnUrl("/masterdata/roles"));
        Assert.False(BrfOnline.Routing.AppRoutes.IsSafeLocalReturnUrl("https://evil.example"));
        Assert.False(BrfOnline.Routing.AppRoutes.IsSafeLocalReturnUrl("//evil.example"));
        Assert.False(BrfOnline.Routing.AppRoutes.IsSafeLocalReturnUrl("/login"));
        Assert.False(BrfOnline.Routing.AppRoutes.IsSafeLocalReturnUrl(""));
    }
}
