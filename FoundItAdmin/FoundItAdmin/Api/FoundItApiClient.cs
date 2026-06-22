using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using FoundItAdmin.Models;

namespace FoundItAdmin.Api;

public class FoundItApiClient
{
    private readonly HttpClient _http;
    private string _baseUrl = "http://localhost:8000/api";
    private string? _token;

    // ── FIX 1 ─────────────────────────────────────────────────────────────────
    // Use TWO separate option sets:
    //   • _snakeOpts  → for serializing REQUEST bodies (snake_case field names)
    //   • _parseOpts  → for deserializing RESPONSES (honours [JsonPropertyName]
    //                   attributes; SnakeCaseLower must NOT be set here because
    //                   it overrides explicit [JsonPropertyName] in .NET STJ)
    // ─────────────────────────────────────────────────────────────────────────
    private static readonly JsonSerializerOptions _snakeOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
    };

    private static readonly JsonSerializerOptions _parseOpts = new()
    {
        PropertyNameCaseInsensitive = true,   // tolerant matching, no renaming policy
    };

    public FoundItApiClient()
    {
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        _http.DefaultRequestHeaders.Add("Accept", "application/json");
    }

    public void SetBaseUrl(string url) => _baseUrl = url.TrimEnd('/');

    public void SetToken(string token)
    {
        _token = token;
        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    public void ClearToken()
    {
        _token = null;
        _http.DefaultRequestHeaders.Authorization = null;
    }

    // ── Auth ─────────────────────────────────────────────────────────────────

    public async Task<LoginResponse> LoginAsync(string email, string password)
    {
        // ── FIX 2 ────────────────────────────────────────────────────────────
        // The Laravel API returns:
        //   { "message": "...", "data": { "user": {...}, "token": "..." } }
        //
        // We must parse the outer envelope first, then extract data.user / data.token.
        // Using PostRawAsync + manual parse avoids the STJ naming-policy conflict.
        // ─────────────────────────────────────────────────────────────────────
        var body = await PostRawAsync("/auth/login",
            new LoginRequest { Email = email, Password = password });

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;

        if (!root.TryGetProperty("data", out var dataEl) ||
            dataEl.ValueKind != JsonValueKind.Object)
            throw new ApiException(200, "Réponse de connexion invalide (pas de champ 'data').");

        // token is at data.token
        if (!dataEl.TryGetProperty("token", out var tokenEl))
            throw new ApiException(200, "Réponse de connexion invalide (pas de champ 'token').");

        // user is at data.user
        if (!dataEl.TryGetProperty("user", out var userEl) ||
            userEl.ValueKind != JsonValueKind.Object)
            throw new ApiException(200, "Réponse de connexion invalide (pas de champ 'user').");

        var user = JsonSerializer.Deserialize<UserDto>(userEl.GetRawText(), _parseOpts)
                   ?? throw new ApiException(200, "Impossible de désérialiser l'utilisateur.");

        return new LoginResponse
        {
            Token = tokenEl.GetString() ?? "",
            User = user,
        };
    }

    public async Task LogoutAsync()
    {
        try { await PostRawAsync("/auth/logout", new { }); } catch { }
        ClearToken();
    }

    // ── Items ────────────────────────────────────────────────────────────────

    public async Task<PaginatedData<ItemDto>> GetItemsAsync(
        string? search = null,
        string? status = null,
        string? sort = "newest",
        int page = 1,
        int perPage = 20)
    {
        var q = new List<string>();
        if (!string.IsNullOrEmpty(search)) q.Add($"search={Uri.EscapeDataString(search)}");
        if (!string.IsNullOrEmpty(status)) q.Add($"status={Uri.EscapeDataString(status)}");
        if (!string.IsNullOrEmpty(sort)) q.Add($"sort={Uri.EscapeDataString(sort)}");
        q.Add($"page={page}");
        q.Add($"per_page={perPage}");

        var body = await GetRawAsync($"/items?{string.Join("&", q)}");
        return ParseWrappedPaginatedResponse<ItemDto>(body);
    }

    // ── Claims ───────────────────────────────────────────────────────────────

    public async Task<PaginatedData<ClaimDto>> GetClaimsAsync(
        string? status = null,
        string? search = null,
        string? sort = "newest",
        int page = 1,
        int perPage = 15)
    {
        var q = new List<string>();
        if (!string.IsNullOrEmpty(status)) q.Add($"status={Uri.EscapeDataString(status)}");
        if (!string.IsNullOrEmpty(search)) q.Add($"search={Uri.EscapeDataString(search)}");
        if (!string.IsNullOrEmpty(sort)) q.Add($"sort={Uri.EscapeDataString(sort)}");
        q.Add($"page={page}");
        q.Add($"per_page={perPage}");

        var body = await GetRawAsync($"/admin/claims?{string.Join("&", q)}");
        return ParseWrappedPaginatedResponse<ClaimDto>(body);
    }

    // ── Single claim ─────────────────────────────────────────────────────────

    public async Task<ClaimDto> GetClaimAsync(int id)
    {
        var body = await GetRawAsync($"/admin/claims/{id}");
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;

        // Try { data: { ... } } envelope first
        if (root.TryGetProperty("data", out var dataEl) &&
            dataEl.ValueKind == JsonValueKind.Object)
        {
            return JsonSerializer.Deserialize<ClaimDto>(dataEl.GetRawText(), _parseOpts)
                   ?? throw new ApiException(200, "Réclamation introuvable.");
        }

        return JsonSerializer.Deserialize<ClaimDto>(root.GetRawText(), _parseOpts)
               ?? throw new ApiException(200, "Réclamation introuvable.");
    }

    // ── Approve / Reject ─────────────────────────────────────────────────────

    public async Task ApproveClaimAsync(int id)
        => await PostRawAsync($"/admin/claims/{id}/approve", new { });

    public async Task RejectClaimAsync(int id, string reason)
        => await PostRawAsync($"/admin/claims/{id}/reject",
               new RejectRequest { RejectionReason = reason });

    // ── HTTP helpers ─────────────────────────────────────────────────────────

    private async Task<string> GetRawAsync(string path)
    {
        var response = await _http.GetAsync(_baseUrl + path);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw ApiException.FromJson((int)response.StatusCode, body);
        return body;
    }

    private async Task<string> PostRawAsync(string path, object payload)
    {
        var json = JsonSerializer.Serialize(payload, _snakeOpts);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _http.PostAsync(_baseUrl + path, content);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw ApiException.FromJson((int)response.StatusCode, body);
        return body;
    }

    // ── JSON pagination parser ────────────────────────────────────────────────

    /// <summary>
    /// Handles the Laravel response shape from ItemController.index:
    ///
    ///   {
    ///     "message": "...",
    ///     "data": {                        ← outer envelope (ApiEnvelope)
    ///       "data":  [ {...}, {...} ],     ← paginated items array
    ///       "links": { ... },
    ///       "meta":  { "current_page", "last_page", "total", "per_page", ... }
    ///     }
    ///   }
    ///
    /// Also tolerates a flat shape where "data" is directly an array.
    /// Throws on unexpected shapes so errors surface in the UI instead of
    /// silently producing an empty grid.
    /// </summary>
    private static PaginatedData<T> ParseWrappedPaginatedResponse<T>(string body)
    {
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;

        // ── Shape A: { data: { data: [...], meta: {...} } }  (standard Laravel)
        if (root.TryGetProperty("data", out var outerData) &&
            outerData.ValueKind == JsonValueKind.Object &&
            outerData.TryGetProperty("data", out var itemsEl) &&
            itemsEl.ValueKind == JsonValueKind.Array)
        {
            var items = JsonSerializer.Deserialize<List<T>>(itemsEl.GetRawText(), _parseOpts) ?? new();
            var meta = new PaginatedMeta { CurrentPage = 1, LastPage = 1, Total = items.Count, PerPage = 20 };

            if (outerData.TryGetProperty("meta", out var metaEl) &&
                metaEl.ValueKind == JsonValueKind.Object)
            {
                if (metaEl.TryGetProperty("current_page", out var cp)) meta.CurrentPage = cp.GetInt32();
                if (metaEl.TryGetProperty("last_page", out var lp)) meta.LastPage = lp.GetInt32();
                if (metaEl.TryGetProperty("per_page", out var pp)) meta.PerPage = pp.GetInt32();
                if (metaEl.TryGetProperty("total", out var tt)) meta.Total = tt.GetInt32();
                // pending_count can also live inside data.meta
                if (metaEl.TryGetProperty("pending_count", out var pc)) meta.PendingCount = pc.GetInt32();
            }

            // pending_count can also live at root meta
            if (root.TryGetProperty("meta", out var rootMeta) &&
                rootMeta.ValueKind == JsonValueKind.Object &&
                rootMeta.TryGetProperty("pending_count", out var rpc))
                meta.PendingCount = rpc.GetInt32();

            return new PaginatedData<T> { Data = items, Meta = meta };
        }

        // ── Shape B: { data: [...] }  (flat, no pagination wrapper)
        if (root.TryGetProperty("data", out var flatData) &&
            flatData.ValueKind == JsonValueKind.Array)
        {
            var items = JsonSerializer.Deserialize<List<T>>(flatData.GetRawText(), _parseOpts) ?? new();
            var meta = new PaginatedMeta { CurrentPage = 1, LastPage = 1, Total = items.Count, PerPage = items.Count };
            return new PaginatedData<T> { Data = items, Meta = meta };
        }

        // ── Unknown shape — throw so the grid shows the error label
        throw new Exception(
            $"Format de réponse inattendu. Début du JSON reçu : {body[..Math.Min(300, body.Length)]}");
    }
}
