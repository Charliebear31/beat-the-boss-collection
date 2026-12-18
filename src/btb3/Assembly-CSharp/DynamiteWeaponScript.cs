using System.Collections;
using UnityEngine;

public class DynamiteWeaponScript : GrenadeWeaponScript
{
	public GameObject sparks;

	public tk2dSprite[] fuse;

	protected override void Start()
	{
		base.Start();
		iTween.MoveTo(sparks, iTween.Hash("path", iTweenPath.GetPath("DynamiteFuse"), "movetopath", false, "easetype", iTween.EaseType.linear, "islocal", true, "time", explosionTime));
		StartCoroutine(BurnFuse());
	}

	protected void LateUpdate()
	{
		sparks.transform.localRotation = Quaternion.Inverse(theTransform.rotation);
	}

	private IEnumerator BurnFuse()
	{
		float burnInterval = explosionTime / (float)fuse.Length;
		for (int i = 0; i < fuse.Length; i++)
		{
			fuse[i].color = Color.clear;
			yield return new WaitForSeconds(burnInterval);
		}
	}
}
