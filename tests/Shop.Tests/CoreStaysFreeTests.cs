using Shop.Core;

namespace Shop.Tests;

public class CoreStaysFreeTests
{
    /// <summary>
    /// The business rules must not know any database or any database library.
    /// If someone adds such a reference to Shop.Core, this test fails and says which one.
    /// </summary>
    [Fact]
    public void The_core_project_references_no_database_library()
    {
        string[] forbidden = ["EntityFramework", "Npgsql", "SqlClient", "System.Data", "Dapper"];

        var references = typeof(Order).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? "");

        Assert.DoesNotContain(references, name => forbidden.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void The_discount_rule_needs_no_database_to_be_tested()
    {
        var keyboard = new Product("KEY", "Keyboard", 50m, 10);

        var order = Order.Place("Sara", [(keyboard, 2)], DateTimeOffset.UtcNow);

        Assert.Equal(10m, order.Discount);
        Assert.Equal(90m, order.Total);
        Assert.Equal(8, keyboard.Stock);
    }
}
