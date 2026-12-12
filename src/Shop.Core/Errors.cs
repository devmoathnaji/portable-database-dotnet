namespace Shop.Core;

/// <summary>A business rule said no. The message is safe to show to the user.</summary>
public class ShopException(string message) : Exception(message);

public class OutOfStockException(string sku, int inStock, int wanted)
    : ShopException($"Not enough stock for {sku}: {inStock} left, {wanted} wanted.");

public class UnknownProductException(string sku) : ShopException($"There is no product with SKU {sku}.");

/// <summary>Someone else changed the same product between our read and our save. Nothing was saved.</summary>
public class StockChangedException() : ShopException("The stock changed while the order was being placed. Please try again.");
