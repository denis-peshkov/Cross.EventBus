namespace Cross.EventBus.Contract.Tests.Extensions;

[TestFixture]
public class GenericTypeExtensionsTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void GetGenericTypeName_For_NonGeneric_Type_Returns_Type_Name()
    {
        typeof(string).GetGenericTypeName().Should().Be("String");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void GetGenericTypeName_For_Generic_Type_Returns_Formatted_Name()
    {
        typeof(List<string>).GetGenericTypeName().Should().Be("List<String>");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void GetGenericTypeName_For_Object_Uses_Runtime_Type()
    {
        object value = new Dictionary<int, string>();

        value.GetGenericTypeName().Should().Be("Dictionary<Int32,String>");
    }
}
