using System.Security.Claims;
using Mams.Core.Constants;
using Mams.Core.Dtos;
using Mams.Core.Entities;
using Mams.Data;
using Mams.Service.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Mams.Service.Services;

public sealed class TicketService(IDbContextFactory<MamsDbContext> contextFactory) : ITicketService
{
    public async Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken ct = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(ct);

        var openStatuses = new[]
        {
            TicketConstants.Statuses.New,
            TicketConstants.Statuses.Assigned,
            TicketConstants.Statuses.InProgress,
            TicketConstants.Statuses.OnHold
        };

        return new DashboardStatsDto
        {
            TotalAssets = await db.MedicalAssets.CountAsync(ct),
            ActiveAssets = await db.MedicalAssets.CountAsync(a => a.Status == AssetConstants.Statuses.Active, ct),
            MaintenanceAssets = await db.MedicalAssets.CountAsync(a => a.Status == AssetConstants.Statuses.InMaintenance, ct),
            OpenTickets = await db.ServiceTickets.CountAsync(t => openStatuses.Contains(t.Status), ct),
            CriticalOpenTickets = await db.ServiceTickets.CountAsync(
                t => openStatuses.Contains(t.Status) && t.Priority == TicketConstants.Priorities.Critical, ct),
            ResolvedTickets = await db.ServiceTickets.CountAsync(
                t => t.Status == TicketConstants.Statuses.Resolved || t.Status == TicketConstants.Statuses.Closed, ct),
            DepartmentsCount = await db.Departments.CountAsync(ct),
            LocationsCount = await db.Locations.CountAsync(ct),
            PendingApprovalsCount = await db.Users.CountAsync(u => u.ApprovalStatus == "Pending", ct),
            ActiveUsersCount = await db.Users.CountAsync(u => u.IsActive && u.IsApproved, ct)
        };
    }

    public async Task<List<TicketDto>> GetTicketsAsync(
        string? search = null,
        string? status = null,
        string? priority = null,
        CancellationToken ct = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var query = db.ServiceTickets
            .AsNoTracking()
            .Include(t => t.MedicalAsset)
            .Include(t => t.ReportedByUser)
            .Include(t => t.AssignedToUser)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(t => t.Status == status);

        if (!string.IsNullOrWhiteSpace(priority))
            query = query.Where(t => t.Priority == priority);

        var items = await query
            .OrderByDescending(t => t.CreatedAtUtc)
            .ToListAsync(ct);

        var dtos = items.Select(t => new TicketDto
        {
            Id = t.Id,
            TicketNumber = t.TicketNumber,
            Title = t.Title,
            Category = t.Category,
            Priority = t.Priority,
            Status = t.Status,
            Description = t.Description,
            ResolutionNotes = t.ResolutionNotes,
            MedicalAssetId = t.MedicalAssetId,
            AssetTag = t.MedicalAsset?.AssetTag ?? string.Empty,
            AssetName = t.MedicalAsset?.Name ?? string.Empty,
            ReportedByUserId = t.ReportedByUserId,
            ReportedByName = t.ReportedByUser?.FullName ?? "Unknown",
            AssignedToUserId = t.AssignedToUserId,
            AssignedToName = t.AssignedToUser?.FullName,
            CreatedAtUtc = t.CreatedAtUtc,
            DueDate = t.DueDate,
            ResolvedAtUtc = t.ResolvedAtUtc,
            ClosedAtUtc = t.ClosedAtUtc
        });

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            dtos = dtos.Where(t =>
                t.TicketNumber.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                t.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                t.AssetTag.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                t.AssetName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (t.AssignedToName?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        return [.. dtos];
    }

    public async Task<(bool Success, string? ErrorMessage, int? TicketId)> CreateTicketAsync(
        ClaimsPrincipal user,
        TicketCreateDto dto,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Tickets.Create);
        var reporterId = ServiceAuthHelper.GetUserId(user)
            ?? throw new UnauthorizedAccessException("User ID claim missing.");

        await using var db = await contextFactory.CreateDbContextAsync(ct);

        if (!await db.MedicalAssets.AnyAsync(a => a.Id == dto.MedicalAssetId, ct))
            return (false, "Selected medical asset does not exist.", null);

        int? assigneeId = null;
        if (dto.AssignedToUserId is > 0)
        {
            ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Tickets.Assign);
            if (!await db.Users.AnyAsync(u => u.Id == dto.AssignedToUserId.Value && u.IsActive && u.IsApproved, ct))
                return (false, "Selected technician is not active.", null);
            assigneeId = dto.AssignedToUserId;
        }

        var ticketNumber = await GenerateNextTicketNumberAsync(db, ct);
        var ticket = new ServiceTicketEntity
        {
            TicketNumber = ticketNumber,
            Title = dto.Title.Trim(),
            Category = dto.Category,
            Priority = dto.Priority,
            Status = assigneeId.HasValue ? TicketConstants.Statuses.Assigned : TicketConstants.Statuses.New,
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
            MedicalAssetId = dto.MedicalAssetId,
            ReportedByUserId = reporterId,
            AssignedToUserId = assigneeId,
            CreatedAtUtc = DateTime.UtcNow,
            DueDate = dto.DueDate
        };

        db.ServiceTickets.Add(ticket);
        await db.SaveChangesAsync(ct);
        return (true, null, ticket.Id);
    }

    public async Task<(bool Success, string? ErrorMessage)> UpdateTicketAsync(
        ClaimsPrincipal user,
        TicketUpdateDto dto,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Tickets.Edit);
        var userId = ServiceAuthHelper.GetUserId(user);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var ticket = await db.ServiceTickets.FirstOrDefaultAsync(t => t.Id == dto.Id, ct);
        if (ticket is null) return (false, "Service ticket not found.");

        if (user.IsInRole(RolesConstants.User) &&
            ticket.ReportedByUserId != userId &&
            ticket.AssignedToUserId != userId)
        {
            return (false, "You can only edit tickets that you reported or are assigned to.");
        }

        ticket.Title = dto.Title.Trim();
        ticket.Category = dto.Category;
        ticket.Priority = dto.Priority;
        ticket.DueDate = dto.DueDate;
        ticket.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        ticket.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> AssignTicketAsync(
        ClaimsPrincipal user,
        int ticketId,
        int? assignedToUserId,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Tickets.Assign);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var ticket = await db.ServiceTickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null) return (false, "Service ticket not found.");

        if (assignedToUserId is > 0)
        {
            if (!await db.Users.AnyAsync(u => u.Id == assignedToUserId.Value && u.IsActive && u.IsApproved, ct))
                return (false, "Selected assignee is not active.");

            ticket.AssignedToUserId = assignedToUserId.Value;
            if (ticket.Status == TicketConstants.Statuses.New)
                ticket.Status = TicketConstants.Statuses.Assigned;
        }
        else
        {
            ticket.AssignedToUserId = null;
            if (ticket.Status == TicketConstants.Statuses.Assigned)
                ticket.Status = TicketConstants.Statuses.New;
        }

        ticket.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> StartWorkAsync(
        ClaimsPrincipal user,
        int ticketId,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Tickets.Resolve);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var ticket = await db.ServiceTickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null) return (false, "Service ticket not found.");

        ticket.Status = TicketConstants.Statuses.InProgress;
        ticket.AssignedToUserId ??= ServiceAuthHelper.GetUserId(user);
        ticket.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> PutOnHoldAsync(
        ClaimsPrincipal user,
        int ticketId,
        string? notes,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Tickets.Resolve);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var ticket = await db.ServiceTickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null) return (false, "Service ticket not found.");

        ticket.Status = TicketConstants.Statuses.OnHold;
        if (!string.IsNullOrWhiteSpace(notes))
            ticket.ResolutionNotes = notes.Trim();
        ticket.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> ResolveTicketAsync(
        ClaimsPrincipal user,
        int ticketId,
        string resolutionNotes,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Tickets.Resolve);

        if (string.IsNullOrWhiteSpace(resolutionNotes))
            return (false, "Please enter resolution notes before resolving the ticket.");

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var ticket = await db.ServiceTickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null) return (false, "Service ticket not found.");

        ticket.Status = TicketConstants.Statuses.Resolved;
        ticket.ResolutionNotes = resolutionNotes.Trim();
        ticket.ResolvedAtUtc = DateTime.UtcNow;
        ticket.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> CloseTicketAsync(
        ClaimsPrincipal user,
        int ticketId,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Tickets.Resolve);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var ticket = await db.ServiceTickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null) return (false, "Service ticket not found.");

        ticket.Status = TicketConstants.Statuses.Closed;
        ticket.ClosedAtUtc = DateTime.UtcNow;
        ticket.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> ReopenTicketAsync(
        ClaimsPrincipal user,
        int ticketId,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Tickets.Resolve);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var ticket = await db.ServiceTickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null) return (false, "Service ticket not found.");

        ticket.Status = TicketConstants.Statuses.InProgress;
        ticket.ResolvedAtUtc = null;
        ticket.ClosedAtUtc = null;
        ticket.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    public async Task<(bool Success, string? ErrorMessage)> DeleteTicketAsync(
        ClaimsPrincipal user,
        int ticketId,
        CancellationToken ct = default)
    {
        ServiceAuthHelper.EnsurePermission(user, PermissionsConstants.Tickets.Delete);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        var ticket = await db.ServiceTickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null) return (false, "Service ticket not found.");

        db.ServiceTickets.Remove(ticket);
        await db.SaveChangesAsync(ct);
        return (true, null);
    }

    private static async Task<string> GenerateNextTicketNumberAsync(MamsDbContext db, CancellationToken ct)
    {
        var nextNumber = (await db.ServiceTickets.MaxAsync(t => (int?)t.Id, ct) ?? 0) + 1;
        string candidate;
        do
        {
            candidate = $"TKT-{nextNumber:D4}";
            nextNumber++;
        }
        while (await db.ServiceTickets.AnyAsync(t => t.TicketNumber == candidate, ct));

        return candidate;
    }
}
