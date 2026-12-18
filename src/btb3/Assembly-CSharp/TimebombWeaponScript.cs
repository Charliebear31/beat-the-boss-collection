using System.Collections;
using UnityEngine;

public class TimebombWeaponScript : GrenadeWeaponScript
{
	public float InitialCD = 0.5f;

	public GameObject CDImage;

	public AudioClip CDBeepSound;

	private tk2dSprite CDSprite;

	protected override void Start()
	{
		base.Start();
		CDImage.GetComponent<Renderer>().enabled = false;
		CDSprite = CDImage.GetComponent<tk2dSprite>();
	}

	protected override IEnumerator WaitAndExplode(float seconds)
	{
		yield return new WaitForSeconds(InitialCD);
		CDImage.GetComponent<Renderer>().enabled = true;
		for (int i = (int)seconds; i >= 1; i--)
		{
			CDSprite.SetSprite("TimebombCD" + i);
			SoundManager.instance.PlaySound(CDBeepSound, theTransform.position);
			yield return new WaitForSeconds(1f);
		}
		DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
	}
}
