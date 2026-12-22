using Dictionaries.Domain.Changes;
using Dictionaries.Domain.Criteria;
using Dictionaries.Domain.Entities;
using Dictionaries.Domain.IRepositories;
using Dictionaries.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Dictionaries.EntityFrameworkCore.Repositories;

/// <summary>按工作空间查询并提交字典变更。</summary>
internal sealed class DictionaryRepository : IDictionaryRepository
{
    /// <summary>当前作用域的字典上下文。</summary>
    private readonly DictionariesDbContext _db;

    /// <summary>绑定字典存储。</summary>
    /// <param name="db">模块上下文。</param>
    public DictionaryRepository(DictionariesDbContext db) => _db = db;

    /// <summary>按工作空间和字典编码查询定义。</summary>
    /// <param name="request">工作空间及定义筛选条件。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>匹配的字典定义。</returns>
    public Task<List<DictionaryDefinition>> DefinitionsAsync(DictionaryCriteria request, CancellationToken cancellationToken) =>
        _db.Set<DictionaryDefinition>().AsNoTracking()
            .Where(x => x.WorkspaceId == request.WorkspaceId && (request.Code == null || x.Code == request.Code))
            .OrderBy(x => x.Code).ToListAsync(cancellationToken);

    /// <summary>在指定工作空间内查询字典选项。</summary>
    /// <param name="request">字典归属及选项筛选条件。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>匹配的字典选项。</returns>
    public Task<List<DictionaryItem>> ItemsAsync(DictionaryCriteria request, CancellationToken cancellationToken) =>
        _db.Set<DictionaryItem>().AsNoTracking()
            .Where(x => x.WorkspaceId == request.WorkspaceId && x.DictionaryId == request.DictionaryId &&
                (request.Code == null || x.Code == request.Code))
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Code).ToListAsync(cancellationToken);

    /// <summary>在同一事务中保存字典变更和审计事件。</summary>
    /// <param name="request">目标条目、并发版本和审计信息。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>写入成功时返回真，发生并发冲突时返回假。</returns>
    public async Task<bool> SaveAsync(DictionaryChange request, CancellationToken cancellationToken)
    {
        object entity = request.Definition ?? (object?)request.Item ?? throw new ArgumentException(nameof(request));
        var version = request.Definition?.RowVersion ?? request.Item!.RowVersion;
        if (version == 1) _db.Add(entity);
        else
        {
            // 只写可编辑字段，稳定编码、归属和创建信息永不参与更新。
            var tracked = _db.Attach(entity);
            foreach (var field in new[] { "Name", "Description", "IsEnabled", "UpdatedAt", "UpdatedBy", "RowVersion" })
                tracked.Property(field).IsModified = true;
            if (entity is DictionaryItem) tracked.Property("SortOrder").IsModified = true;
            tracked.Property("RowVersion").OriginalValue = version - 1;
        }
        _db.Add(request.Event);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException) { return false; }
        catch (DbUpdateException error) when (error.InnerException is System.Data.Common.DbException { SqlState: "23505" })
        {
            return false;
        }
        finally
        {
            _db.ChangeTracker.Clear();
        }
    }
}
