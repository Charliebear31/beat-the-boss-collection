using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WhatsNewPanelScript : PanelScript
{
	public GameObject whatsNewContainerPrefab;

	private List<Transform> allItemContainerGOs = new List<Transform>();

	private const float ITEM_GAP = 0.5f;

	protected override void Start()
	{
		base.Start();
		pressButtonDestroyPanel = false;
		yesButtonDelegate = (YesButtonDelegate)Delegate.Combine(yesButtonDelegate, new YesButtonDelegate(YesButtonPressedDelegate));
	}

	private void YesButtonPressedDelegate(PanelScript iPanelScript)
	{
		UnityEngine.Object.Destroy(base.gameObject);
	}

	private IEnumerator TestShowPanel()
	{
		yield return new WaitForSeconds(0.3f);
		AddNewItem(WeaponID.Fart);
		AddNewItem(WeaponID.Pinata);
		AddNewItem(WeaponID.M1911);
		AddNewItem(WeaponID.JavelinLauncher);
		UpdateItemsPosition();
	}

	public void AddNewItem(WeaponID iWeaponID)
	{
		Transform transform = UnityEngine.Object.Instantiate(whatsNewContainerPrefab).transform;
		transform.parent = theTransform;
		WhatsNewContainerScript component = transform.GetComponent<WhatsNewContainerScript>();
		if (component != null)
		{
			component.InitWhatsNewContainer(iWeaponID);
		}
		allItemContainerGOs.Add(transform);
	}

	public void UpdateItemsPosition()
	{
		float num = 0.25f - (float)allItemContainerGOs.Count * 0.5f / 2f;
		for (int i = 0; i < allItemContainerGOs.Count; i++)
		{
			allItemContainerGOs[i].localPosition = new Vector3(num + 0.5f * (float)i, -0.1f, -0.1f);
		}
	}
}
