using UnityEngine.Purchasing;

public class IAPProduct
{
	public IAPItem iapItem { get; private set; }

	public Product unityIAPProduct { get; private set; }

	public string productID { get; private set; }

	public decimal price { get; private set; }

	public string formattedPrice { get; private set; }

	public string currencyCode { get; private set; }

	public string title { get; private set; }

	public string description { get; private set; }

	public IAPProduct(Product product)
	{
		iapItem = IAPController.GetIAPItem(product.definition.id);
		unityIAPProduct = product;
		productID = product.definition.id;
		price = product.metadata.localizedPrice;
		formattedPrice = product.metadata.localizedPriceString;
		currencyCode = product.metadata.isoCurrencyCode;
		title = product.metadata.localizedTitle;
		description = product.metadata.localizedDescription;
	}

	public override string ToString()
	{
		return $"[IAPProduct: iapItem={iapItem}, unityIAPProduct={unityIAPProduct}, productID={productID}, price={price}, formattedPrice={formattedPrice}, currencyCode={currencyCode}, title={title}, description={description}]";
	}
}
