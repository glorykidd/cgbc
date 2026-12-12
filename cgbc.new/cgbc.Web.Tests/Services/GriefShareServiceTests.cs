using System.ComponentModel.DataAnnotations;
using cgbc.Web.Data;
using cgbc.Web.Models;
using cgbc.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace cgbc.Web.Tests.Services;

public class GriefShareServiceTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly EmailService _email;
    private readonly GriefShareService _service;

    public GriefShareServiceTests()
    {
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite("DataSource=:memory:").Options);
        _db.Database.OpenConnection();
        _db.Database.Migrate();

        // Empty config: email sends are skipped and CAPTCHA verification is off.
        var config = new ConfigurationBuilder().Build();
        _email = new EmailService(config, NullLogger<EmailService>.Instance);
        var turnstile = new TurnstileService(new UnusedHttpClientFactory(), config, NullLogger<TurnstileService>.Instance);
        _service = new GriefShareService(_db, _email, turnstile);
    }

    private sealed class UnusedHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }

    public void Dispose()
    {
        _db.Database.CloseConnection();
        _db.Dispose();
    }

    private static GriefShareInterestForm ValidForm() => new()
    {
        Name = "Jane Doe",
        Email = "jane@example.com",
        PreferredMonth = 3
    };

    private static List<ValidationResult> Validate(GriefShareInterestForm form)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(form, new ValidationContext(form), results, validateAllProperties: true);
        return results;
    }

    [Theory]
    [InlineData("jane@example.com", null)]
    [InlineData("", "502-555-0100")]
    [InlineData("jane@example.com", "(502) 555-0100")]
    public void Form_AcceptsEitherContactMethod(string? email, string? phone)
    {
        var form = ValidForm();
        form.Email = email;
        form.Phone = phone;

        Assert.Empty(Validate(form));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "   ")]
    [InlineData("not-an-email", null)]
    [InlineData(null, "abc")]
    public void Form_RejectsMissingOrInvalidContact(string? email, string? phone)
    {
        var form = ValidForm();
        form.Email = email;
        form.Phone = phone;

        Assert.NotEmpty(Validate(form));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(13)]
    public void Form_RejectsMissingOrOutOfRangeMonth(int? month)
    {
        var form = ValidForm();
        form.PreferredMonth = month;

        Assert.NotEmpty(Validate(form));
    }

    [Fact]
    public async Task SubmitAsync_SavesResponse_WithBlankContactStoredAsNull()
    {
        var form = ValidForm();
        form.Phone = "  ";

        var result = await _service.SubmitAsync(form);

        Assert.Equal(ConnectionCardSubmitResult.Success, result);
        var saved = Assert.Single(await _service.GetAllAsync());
        Assert.Equal("March", saved.PreferredMonthName);
        Assert.Null(saved.Phone);
    }

    [Fact]
    public async Task SubmitAsync_HoneypotFilled_DoesNotSave()
    {
        var form = ValidForm();
        form.Website = "http://spam.example.com";

        Assert.Equal(ConnectionCardSubmitResult.SpamRejected, await _service.SubmitAsync(form));
        Assert.Empty(await _service.GetAllAsync());
    }

    [Fact]
    public async Task DeleteAsync_RemovesResponse()
    {
        await _service.SubmitAsync(ValidForm());
        var saved = Assert.Single(await _service.GetAllAsync());

        Assert.True(await _service.DeleteAsync(saved.Id));
        Assert.Empty(await _service.GetAllAsync());
    }

    [Fact]
    public void ParseRecipients_SplitsAndFlagsInvalidEntries()
    {
        var (valid, invalid) = EmailService.ParseRecipients("a@example.com; b@example.com, nope, A@example.com");

        Assert.Equal(["a@example.com", "b@example.com"], valid);
        Assert.Equal(["nope"], invalid);
    }

    [Fact]
    public void BuildGriefShareHtml_EncodesInputAndTotalsByMonth()
    {
        var html = EmailService.BuildGriefShareHtml("Responses",
        [
            new GriefShareInterest { Name = "<script>x</script>", PreferredMonth = 3 },
            new GriefShareInterest { Name = "Sam", PreferredMonth = 3 }
        ]);

        Assert.DoesNotContain("<script>", html);
        Assert.Contains("March: 2", html);
    }

    [Fact]
    public async Task SendGriefShareResponsesAsync_ReportsFailure_WhenEmailNotConfigured()
    {
        var failed = await _email.SendGriefShareResponsesAsync([], ["a@example.com"]);

        Assert.Equal(["a@example.com"], failed);
    }

    [Fact]
    public async Task ReadAcknowledgedAndNotes_ArePersisted()
    {
        await _service.SubmitAsync(ValidForm());
        var id = Assert.Single(await _service.GetAllAsync()).Id;
        Assert.Equal(1, await _service.GetUnreadCountAsync());

        await _service.SetReadAsync(id, true);
        await _service.SetAcknowledgedAsync(id, true);
        await _service.AddNoteAsync(id, "Called back", "Admin");
        _db.ChangeTracker.Clear();

        var saved = await _service.GetByIdWithNotesAsync(id);
        Assert.True(saved!.IsRead);
        Assert.True(saved.IsAcknowledged);
        Assert.Equal("Called back", Assert.Single(saved.Notes).Message);
        Assert.Equal(0, await _service.GetUnreadCountAsync());
    }

    [Fact]
    public async Task SearchAsync_FiltersByTermAndReadState()
    {
        await _service.SubmitAsync(ValidForm());
        var other = ValidForm();
        other.Name = "Sam Smith";
        other.Email = null;
        other.Phone = "502-555-0100";
        await _service.SubmitAsync(other);

        Assert.Equal("Sam Smith", Assert.Single((await _service.SearchAsync("sam", null, 1, 25)).Items).Name);
        Assert.Equal(2, (await _service.SearchAsync(null, false, 1, 25)).TotalCount);
        Assert.Empty((await _service.SearchAsync(null, true, 1, 25)).Items);
        Assert.Equal(2, (await _service.GetMonthCountsAsync())[3]);
    }

    [Fact]
    public async Task SendGriefShareReplyAsync_ReturnsFalse_WithoutAnEmailAddress()
    {
        var interest = new GriefShareInterest { Name = "Sam", PreferredMonth = 3 };

        Assert.False(await _email.SendGriefShareReplyAsync(interest, "Hello", "Message", null));
    }

    [Fact]
    public void BuildReplyHtml_EncodesMessage()
    {
        Assert.DoesNotContain("<b>", EmailService.BuildReplyHtml("<b>hi</b>"));
    }

    [Theory]
    [InlineData("a b <c@d")]
    [InlineData("a b@c")]
    [InlineData("\"a@b")]
    [InlineData("(a@b")]
    [InlineData("<a@b")]
    [InlineData("a@b>")]
    [InlineData("a:@b")]
    public async Task SendGriefShareReplyAsync_UnparsableReplyTo_ReturnsFalseInsteadOfThrowing(string replyTo)
    {
        // Mail must look configured, or the send is skipped before the reply-to address is read.
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Email:FromAddress"] = "noreply@example.com",
            ["Email:SmtpHost"] = "127.0.0.1",
            ["Email:SmtpPort"] = "1",
            ["Email:Username"] = "user",
            ["Email:Password"] = "unused"
        }).Build();
        var email = new EmailService(config, NullLogger<EmailService>.Instance);
        var interest = new GriefShareInterest { Name = "Sam", Email = "sam@example.com", PreferredMonth = 3 };

        Assert.Empty(EmailService.ParseRecipients(replyTo).Valid);
        Assert.False(await email.SendGriefShareReplyAsync(interest, "Hello", "Message", replyTo));
    }
}
