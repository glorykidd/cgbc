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
            .OrderByDescending(i => i.SubmittedAt)
            .ToListAsync();

    public async Task<(List<GriefShareInterest> Items, int TotalCount)> SearchAsync(
        string? searchTerm, bool? isReadFilter, int page, int pageSize)
    {
        var query = _db.GriefShareInterests.AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.ToLower();
            query = query.Where(i =>
                i.Name.ToLower().Contains(term) ||
                (i.Email != null && i.Email.ToLower().Contains(term)) ||
                (i.Phone != null && i.Phone.ToLower().Contains(term)));
        }

        if (isReadFilter.HasValue)
            query = query.Where(i => i.IsRead == isReadFilter.Value);

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(i => i.SubmittedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<Dictionary<int, int>> GetMonthCountsAsync() =>
        await _db.GriefShareInterests
            .GroupBy(i => i.PreferredMonth)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count);

    public async Task<int> GetTotalCountAsync() => await _db.GriefShareInterests.CountAsync();

    public async Task<int> GetUnreadCountAsync() => await _db.GriefShareInterests.CountAsync(i => !i.IsRead);

    public async Task<GriefShareInterest?> GetByIdWithNotesAsync(int id) =>
        await _db.GriefShareInterests
            .Include(i => i.Notes.OrderBy(n => n.CreatedAt))
            .FirstOrDefaultAsync(i => i.Id == id);

    public async Task SetReadAsync(int id, bool isRead)
    {
        var interest = await _db.GriefShareInterests.FindAsync(id);
        if (interest != null) { interest.IsRead = isRead; await _db.SaveChangesAsync(); }
    }

    public async Task SetAcknowledgedAsync(int id, bool acknowledged)
    {
        var interest = await _db.GriefShareInterests.FindAsync(id);
        if (interest != null) { interest.IsAcknowledged = acknowledged; await _db.SaveChangesAsync(); }
    }

    public async Task<GriefShareNote> AddNoteAsync(int interestId, string message, string createdBy)
    {
        var note = new GriefShareNote
        {
            GriefShareInterestId = interestId,
            Message = message,
            CreatedBy = createdBy,
            CreatedAt = DateTime.UtcNow
        };
        _db.GriefShareNotes.Add(note);
        await _db.SaveChangesAsync();
        return note;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var interest = await _db.GriefShareInterests.FindAsync(id);
        if (interest == null) return false;

        _db.GriefShareInterests.Remove(interest);
        return await _db.SaveChangesAsync() > 0;
    }
}
