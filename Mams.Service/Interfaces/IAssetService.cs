using System.Security.Claims;
using Mams.Core.Dtos;

namespace Mams.Service.Interfaces;

public interface IAssetService
{
    Task<List<AssetDto>> GetAssetsAsync(string? search = null, string? status = null, string? category = null, int? departmentId = null, CancellationToken ct = default);
    Task<AssetFormDto?> GetAssetForEditAsync(int id, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage, int? AssetId)> SaveAssetAsync(ClaimsPrincipal user, AssetFormDto dto, CancellationToken ct = default);
    Task<(bool Success, string? ErrorMessage)> DeleteAssetAsync(ClaimsPrincipal user, int id, CancellationToken ct = default);
}
