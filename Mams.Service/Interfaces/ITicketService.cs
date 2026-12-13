using System.Security.Claims;
using Mams.Core.Dtos;

namespace Mams.Service.Interfaces;

public interface ITicketService
{
    Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken ct = default);
    Task<List<TicketDto>> GetTicketsAsync(string? search = null, string? status = null, string? priority = null, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage, int? TicketId)> CreateTicketAsync(ClaimsPrincipal user, TicketCreateDto dto, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> UpdateTicketAsync(ClaimsPrincipal user, TicketUpdateDto dto, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> AssignTicketAsync(ClaimsPrincipal user, int ticketId, int? assignedToUserId, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> StartWorkAsync(ClaimsPrincipal user, int ticketId, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> PutOnHoldAsync(ClaimsPrincipal user, int ticketId, string? notes, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> ResolveTicketAsync(ClaimsPrincipal user, int ticketId, string resolutionNotes, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> CloseTicketAsync(ClaimsPrincipal user, int ticketId, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> ReopenTicketAsync(ClaimsPrincipal user, int ticketId, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> DeleteTicketAsync(ClaimsPrincipal user, int ticketId, CancellationToken ct = default);
}
