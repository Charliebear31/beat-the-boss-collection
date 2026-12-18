using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WhatsNewPanelScript : PanelScript
{
	private const float ITEM_GAP = 0.48f;

	public GameObject whatsNewContainerPrefab;

	public tk2dButton yesButtonTK;

	public tk2dButton closeButtonTK;

	private List<Transform> allItemContainerGOs = new List<Transform>();

	protected void Start()
	{
		pressButtonDestroyPanel = true;
		yesButtonTK.viewCamera = PlayScene.instance.HUDCamera;
		closeButtonTK.viewCamera = PlayScene.instance.HUDCamera;
		yesButtonTK.ButtonPressedEvent += YesButtonTKHandler;
		closeButtonTK.ButtonPressedEvent += YesButtonTKHandler;
	}

	private void YesButtonTKHandler(tk2dButton sender)
	{
		YesButtonPressedDelegate(null);
	}

	private void YesButtonPressedDelegate(PanelScript iPanelScript)
	{
		Object.Destroy(base.gameObject);
	}

	private IEnumerator TestShowPanel()
	{
		yield return new WaitForSeconds(0.3f);
		UpdateItemsPosition();
	}

	public void AddNewItem(WeaponID iWeaponID)
	{
		Transform transform = (Object.Instantiate(whatsNewContainerPrefab) as GameObject).transform;
		transform.parent = base.transform;
		WhatsNewContainerScript component = transform.GetComponent<WhatsNewContainerScript>();
		if (component != null)
		{
			component.InitWhatsNewContainer(iWeaponID);
			component.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
		}
		allItemContainerGOs.Add(transform);
	}

	public void UpdateItemsPosition()
	{
		float num = 0.24f - (float)allItemContainerGOs.Count * 0.48f / 2f;
		float y = 0f;
		float num2 = 1.2f;
		if (allItemContainerGOs.Count >= 5)
		{
			y = 0.33f;
		}
		for (int i = 0; i < allItemContainerGOs.Count; i++)
		{
			allItemContainerGOs[i].localPosition = new Vector3(num + 0.48f * (float)(i % 5) + num2, y, -0.1f);
			if (i >= 4)
			{
				y = -0.18f;
			}
		}
	}
}
