using Dictionaries.Domain.Criteria;
using Dictionaries.Domain.IServices;
using Dictionaries.Domain.Services;
using Xunit;

/// <summary>独立验证字典业务约束，无需宿主或数据库。</summary>
public sealed class DictionaryDomainServiceTests
{
    /// <summary>检查定义与选项的编码边界和排序约束。</summary>
    /// <param name="definition">字典编码。</param>
    /// <param name="item">选项编码，空值表示定义。</param>
    /// <param name="order">显示顺序。</param>
    /// <param name="valid">期望校验结果。</param>
    [Theory]
    [InlineData("tool_category", null, 0, true)]
    [InlineData("tool_category", null, 1, false)]
    [InlineData("tool_category", "teaching", 10, true)]
    [InlineData("tool_category", "teaching", -1, false)]
    [InlineData("tool_category", "Upper", 1, false)]
    [InlineData("1invalid", "teaching", 0, false)]
    public void ValidatesDefinitionAndItem(string definition, string? item, int order, bool valid)
    {
        IDictionaryDomainService service = new DictionaryDomainService();
        var criteria = new DictionaryEntryCriteria
        {
            DictionaryCode = definition,
            ItemCode = item,
            Name = "教学",
            SortOrder = order
        };
        Assert.Equal(valid, service.IsValid(criteria));
    }
}
