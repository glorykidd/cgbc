using cgbc.Web.Data;
using cgbc.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace cgbc.Web.Services;

public class GriefShareService
{
    private readonly AppDbContext _db;
    private readonly EmailService _email;
    private readonly TurnstileService _turnstile;

    /// <summary>Submissions faster than this after the form renders are treated as bots.</summary>
    private static readonly TimeSpan MinimumFillTime = TimeSpan.FromSeconds(3);

    public GriefShareService(AppDbContext db, EmailService email, TurnstileService turnstile)
    {
        _db = db;
        _email = email;
        _turnstile = turnstile;
    }

    public async Task<ConnectionCardSubmitResult> SubmitAsync(
        GriefShareInterestForm form,
        DateTime? formRenderedAtUtc = null,
        string? captchaToken = null,
        string? remoteIp = null)
    {
        if (!string.IsNullOrWhiteSpace(form.Website))
            return ConnectionCardSubmitResult.SpamRejected;

        if (formRenderedAtUtc.HasValue && DateTime.UtcNow - formRenderedAtUtc.Value < MinimumFillTime)
            return ConnectionCardSubmitResult.SpamRejected;

        if (_turnstile.IsConfigured && !await _turnstile.VerifyAsync(captchaToken, remoteIp))
            return ConnectionCardSubmitResult.CaptchaFailed;

        var interest = new GriefShareInterest
        {
            Name = form.Name.Trim(),
            Email = string.IsNullOrWhiteSpace(form.Email) ? null : form.Email.Trim(),
            Phone = string.IsNullOrWhiteSpace(form.Phone) ? null : form.Phone.Trim(),
            PreferredMonth = form.PreferredMonth!.Value,
            SubmittedAt = DateTime.UtcNow
        };

        _db.GriefShareInterests.Add(interest);
        if (await _db.SaveChangesAsync() == 0)
            return ConnectionCardSubmitResult.SaveFailed;

        await _email.SendGriefShareNotificationAsync(interest);

        return ConnectionCardSubmitResult.Success;
    }

    public async Task<List<GriefShareInterest>> GetAllAsync() =>
        await _db.GriefShareInterests
            .AsNoTracking()
            .OrderByDescending(i => i.SubmittedAt)
            .ToListAsync();

    public async Task<bool> DeleteAsync(int id)
    {
        var interest = await _db.GriefShareInterests.FindAsync(id);
        if (interest == null) return false;

        _db.GriefShareInterests.Remove(interest);
        return await _db.SaveChangesAsync() > 0;
    }
}
