namespace VectorService.Contracts.Requests;

/// <summary>按向量标识批量删除指定索引中的记录。</summary>
public sealed class DeleteVectorsRequest
{
    /// <summary>待删除的向量标识集合。</summary>
    public required IReadOnlyList<string> VectorIds { get; init; }
}
