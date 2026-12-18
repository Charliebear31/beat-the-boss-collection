public class IAPProduct
{
	public string productId { get; private set; }

	public string title { get; private set; }

	public string price { get; private set; }

	public string description { get; private set; }

	public string currencyCode { get; private set; }

	public IAPProduct(GoogleSkuInfo prod)
	{
		productId = prod.productId;
		title = prod.title;
		price = prod.price;
		description = prod.description;
		currencyCode = prod.priceCurrencyCode;
	}

	public override string ToString()
	{
		return $"[IAPProduct[: productId: {productId}, title: {title}, price: {price}, description: {description}, priceCurrencyCode: {currencyCode}]";
	}
}
