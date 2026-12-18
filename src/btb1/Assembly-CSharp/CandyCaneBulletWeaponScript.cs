using System.Collections;
using UnityEngine;

public class CandyCaneBulletWeaponScript : GunWeaponScript
{
	protected override void Start()
	{
		base.Start();
		float num = Random.Range(0.5f, 1f);
		Vector3 localScale = base.gameObject.transform.localScale;
		localScale *= num;
		base.gameObject.transform.localScale = localScale;
	}

	public void FireCandyCaneShotgunBullet(int iNumBullet, int iTotalBullets)
	{
		Transform transform = base.gameObject.transform;
		transform.localRotation = Quaternion.identity;
		transform.localPosition = new Vector3(MuzzlePosition.y, 0f - MuzzlePosition.x, MuzzlePosition.z);
		float num = 10f;
		base.gameObject.rigidbody.AddRelativeForce(initialForce * (float)(iNumBullet - iTotalBullets / 2) / (float)iTotalBullets * num, (0f - initialForce) * base.gameObject.rigidbody.mass * Random.Range(0f, 1f), 0f);
		GHUtility.PlaySound(creationSounds, base.transform.position);
		StartCoroutine(WaitAndReleaseParent());
	}

	private IEnumerator WaitAndReleaseParent()
	{
		yield return new WaitForSeconds(0.02f);
		if (base.gameObject.transform.parent != null && base.gameObject.transform.parent.gameObject.GetComponent<LauncherScript>() != null)
		{
			base.gameObject.transform.parent = base.gameObject.transform.parent.parent;
		}
		base.gameObject.transform.localScale = new Vector3(1f, 1f, 1f);
	}
}
