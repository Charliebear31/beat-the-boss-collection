using System.Collections;
using UnityEngine;

public class TinySpiderWeaponManager : WeaponManager
{
	public GameObject spiderWeb;

	public GameObject webImage;

	public GameObject spider1;

	public GameObject spider2;

	public GameObject spider3;

	public Transform spiderEnd1;

	public Transform spiderEnd2;

	public Transform spiderEnd3;

	public float webTime = 0.1f;

	public float spiderTimeMin = 0.2f;

	public float spiderTimeMax = 0.5f;

	public float swarmTime = 2f;

	protected override void Start()
	{
		base.Start();
		StartCoroutine(animateWeb());
		StartCoroutine(animateSpider(spider1, spiderEnd1));
		StartCoroutine(animateSpider(spider2, spiderEnd2));
		StartCoroutine(animateSpider(spider3, spiderEnd3));
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		base.WeaponManagerAction(iTouchedGO, iBeganPos, iEndedPos, iTouchType);
		switch (iTouchType)
		{
		case TouchType.OnBegan:
		case TouchType.OnMoved:
		{
			Vector3 position = iEndedPos;
			position.z = -0.54f;
			theTransform.position = position;
			break;
		}
		case TouchType.OnEnded:
			theTransform.position = GHConst.POS_OFF_SCREEN;
			break;
		}
	}

	protected IEnumerator animateWeb()
	{
		if (webImage != null)
		{
			while (true)
			{
				GHTool.ScaleTo(webImage.gameObject, new Vector3(0.95f, 0.95f, 1f), webTime);
				yield return new WaitForSeconds(webTime);
				GHTool.ScaleTo(webImage.gameObject, new Vector3(1f, 1f, 1f), webTime);
				yield return new WaitForSeconds(webTime);
			}
		}
		yield return new WaitForSeconds(webTime);
	}

	protected IEnumerator animateSpider(GameObject spiderPrefab, Transform spiderEndPosition)
	{
		if (spiderPrefab != null && spiderEndPosition != null)
		{
			Vector3 beginPosition = spiderPrefab.transform.localPosition;
			Vector3 endPosition = spiderEndPosition.localPosition;
			float spiderTime = Random.Range(spiderTimeMin, spiderTimeMax);
			while (true)
			{
				GHTool.Move(spiderPrefab, beginPosition, endPosition, spiderTime);
				yield return new WaitForSeconds(spiderTime);
				GHTool.Move(spiderPrefab, endPosition, beginPosition, spiderTime);
				yield return new WaitForSeconds(spiderTime);
			}
		}
		yield return new WaitForSeconds(webTime);
	}
}
