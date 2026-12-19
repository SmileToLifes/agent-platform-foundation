using Dictionaries.Application.Contracts;
using Dictionaries.Domain;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Dictionaries.Application;

/// <summary>按主体授权读写字典，业务校验与历史解析分开处理。</summary>
public sealed class DictionaryAppService : IDictionaryAppService
{
    /// <summary>稳定的字典及选项编码格式。</summary>
    private static readonly Regex CodePattern = new(@"\A[a-z][a-z0-9_]{0,63}\z", RegexOptions.CultureInvariant);
    /// <summary>当前认证范围。</summary>
    private readonly IDictionaryAccess _access;
    /// <summary>模块仓储。</summary>
    private readonly IDictionaryRepository _repository;

    /// <summary>绑定访问范围与仓储。</summary>
    /// <param name="access">当前请求权限。</param>
    /// <param name="repository">字典存储。</param>
    public DictionaryAppService(IDictionaryAccess access, IDictionaryRepository repository)
    {
        _access = access;
        _repository = repository;
    }

    /// <inheritdoc />
    public async Task<DictionaryResult> ListAsync(DictionaryQueryRequest request, CancellationToken cancellationToken)
    {
        if (_access.Current is not { } scope) return Forbidden;
        var definitions = await _repository.DefinitionsAsync(new DictionaryCriteria
        {
            WorkspaceId = scope.WorkspaceId,
            Code = request.DictionaryCode
        }, cancellationToken);
        if (request.DictionaryCode is null)
            return new DictionaryResult { Items = definitions.Where(x => x.IsEnabled || request.IncludeDisabled).Select(Map).ToArray() };
        if (definitions.SingleOrDefault() is not { } parent) return Missing;
        if (!parent.IsEnabled && !request.IncludeDisabled) return new DictionaryResult { Items = [] };
        var rows = await _repository.ItemsAsync(new DictionaryCriteria
        {
            WorkspaceId = scope.WorkspaceId,
            DictionaryId = parent.Id
        }, cancellationToken);
        return new DictionaryResult
        {
            Items = rows.Where(x => x.IsEnabled || request.IncludeDisabled)
                .Select(x => Map(x) with { IsAvailable = x.IsEnabled && parent.IsEnabled }).ToArray()
        };
    }

    /// <inheritdoc />
    public async Task<DictionaryResult> ResolveAsync(DictionaryCodesRequest request, CancellationToken cancellationToken)
    {
        if (_access.Current is null) return Forbidden;
        if (!CodePattern.IsMatch(request.DictionaryCode ?? "") || request.Codes is not { Count: > 0 and <= 500 })
            return Invalid;
        var result = await ListAsync(new DictionaryQueryRequest
        {
            DictionaryCode = request.DictionaryCode,
            IncludeDisabled = true
        }, cancellationToken);
        if (result.Error != null) return result;
        var codes = request.Codes.ToHashSet(StringComparer.Ordinal);
        var items = result.Items.Where(x => codes.Contains(x.Code)).ToArray();
        return new DictionaryResult { Error = items.Length == codes.Count ? null : "unknown_code", Items = items };
    }

    /// <inheritdoc />
    public async Task<DictionaryResult> ValidateAsync(DictionaryCodesRequest request, CancellationToken cancellationToken)
    {
        var result = await ResolveAsync(request, cancellationToken);
        return result.Items.Any(x => !x.IsAvailable) ? Invalid : result;
    }

    /// <inheritdoc />
    public async Task<DictionaryResult> SaveAsync(SaveDictionaryRequest request, CancellationToken cancellationToken)
    {
        if (_access.Current is not { CanManage: true } scope) return Forbidden;
        var entry = request.Entry;
        if (request.DictionaryCode is null || entry is null || string.IsNullOrWhiteSpace(entry.Name) || entry.Name.Length > 128 ||
            entry.Description?.Length > 512 || entry.SortOrder < 0 || entry.RowVersion is < 0 or long.MaxValue ||
            !CodePattern.IsMatch(request.DictionaryCode) ||
            (request.ItemCode is null ? entry.SortOrder != 0 : !CodePattern.IsMatch(request.ItemCode)))
            return Invalid;

        var parent = (await _repository.DefinitionsAsync(new DictionaryCriteria
        {
            WorkspaceId = scope.WorkspaceId,
            Code = request.DictionaryCode
        }, cancellationToken)).SingleOrDefault();
        var now = DateTimeOffset.UtcNow;
        DictionaryDefinition? definition = null;
        DictionaryItem? item = null;
        object? before;
        DictionaryItemDto saved;
        if (request.ItemCode is null)
        {
            if ((parent?.RowVersion ?? 0) != entry.RowVersion) return Conflict;
            before = parent;
            definition = new DictionaryDefinition
            {
                Id = parent?.Id ?? Guid.CreateVersion7(),
                WorkspaceId = scope.WorkspaceId,
                Code = request.DictionaryCode,
                Name = entry.Name.Trim(),
                Description = entry.Description,
                IsEnabled = entry.IsEnabled,
                CreatedAt = parent?.CreatedAt ?? now,
                CreatedBy = parent?.CreatedBy ?? scope.ActorId,
                UpdatedAt = now,
                UpdatedBy = scope.ActorId,
                RowVersion = entry.RowVersion + 1
            };
            saved = Map(definition);
        }
        else
        {
            if (parent is null) return Missing;
            var old = (await _repository.ItemsAsync(new DictionaryCriteria
            {
                WorkspaceId = scope.WorkspaceId,
                DictionaryId = parent.Id,
                Code = request.ItemCode
            }, cancellationToken)).SingleOrDefault();
            if ((old?.RowVersion ?? 0) != entry.RowVersion) return Conflict;
            before = old;
            item = new DictionaryItem
            {
                Id = old?.Id ?? Guid.CreateVersion7(),
                WorkspaceId = scope.WorkspaceId,
                Code = request.ItemCode,
                DictionaryId = parent.Id,
                SortOrder = entry.SortOrder,
                Name = entry.Name.Trim(),
                Description = entry.Description,
                IsEnabled = entry.IsEnabled,
                CreatedAt = old?.CreatedAt ?? now,
                CreatedBy = old?.CreatedBy ?? scope.ActorId,
                UpdatedAt = now,
                UpdatedBy = scope.ActorId,
                RowVersion = entry.RowVersion + 1
            };
            saved = Map(item) with { IsAvailable = parent.IsEnabled && item.IsEnabled };
        }

        var change = new DictionaryChange
        {
            Definition = definition,
            Item = item,
            Event = new DictionaryOutbox
            {
                Id = Guid.CreateVersion7(),
                WorkspaceId = scope.WorkspaceId,
                ActorId = scope.ActorId,
                CreatedAt = now,
                Payload = JsonSerializer.Serialize(new { request.DictionaryCode, request.ItemCode, before, after = saved })
            }
        };
        return await _repository.SaveAsync(change, cancellationToken)
            ? new DictionaryResult { Items = [saved] } : Conflict;
    }

    /// <summary>投影记录并保留自身启用状态。</summary>
    /// <param name="value">持久化记录。</param>
    /// <returns>供应用契约使用的条目。</returns>
    private static DictionaryItemDto Map(DictionaryDefinition value) => new()
    {
        Code = value.Code,
        IsAvailable = value.IsEnabled,
        Entry = new DictionaryEntryDto
        {
            Name = value.Name,
            Description = value.Description,
            RowVersion = value.RowVersion,
            IsEnabled = value.IsEnabled,
            SortOrder = 0
        }
    };

    /// <summary>投影记录并保留自身启用状态。</summary>
    /// <param name="value">持久化记录。</param>
    /// <returns>供应用契约使用的条目。</returns>
    private static DictionaryItemDto Map(DictionaryItem value) => new()
    {
        Code = value.Code,
        IsAvailable = value.IsEnabled,
        Entry = new DictionaryEntryDto
        {
            Name = value.Name,
            Description = value.Description,
            RowVersion = value.RowVersion,
            IsEnabled = value.IsEnabled,
            SortOrder = value.SortOrder
        }
    };

    /// <summary>缺少操作权限。</summary>
    private static DictionaryResult Forbidden => new() { Error = "forbidden", Items = [] };
    /// <summary>未找到字典。</summary>
    private static DictionaryResult Missing => new() { Error = "not_found", Items = [] };
    /// <summary>输入无效或选项停用。</summary>
    private static DictionaryResult Invalid => new() { Error = "invalid", Items = [] };
    /// <summary>版本过期或重复创建。</summary>
    private static DictionaryResult Conflict => new() { Error = "version_conflict", Items = [] };
}
