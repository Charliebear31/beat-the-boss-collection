using UnityEngine;

public class PopulateWeaponsList : MonoBehaviour
{
	public UIScrollList list;

	public GameObject itemPrefab;

	private void Start()
	{
		for (int i = 0; i < 7; i++)
		{
			UIListItem uIListItem = (UIListItem)list.CreateItem(itemPrefab, (i + 1) * 10 + " Test");
			uIListItem.Data = (i + 1) * 10;
		}
		list.SetSelectedItem(0);
	}

	private void Update()
	{
	}
}
