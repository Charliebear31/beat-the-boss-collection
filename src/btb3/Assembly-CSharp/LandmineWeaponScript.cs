using System.Collections;
using UnityEngine;

public class LandmineWeaponScript : GrenadeWeaponScript
{
	public AudioClip beepSound;

	protected bool hasTriggered;

	public static FixedJoint[] theTower = new FixedJoint[7];

	protected override void Start()
	{
		DraggableObject component = base.gameObject.GetComponent<DraggableObject>();
		if (component != null)
		{
			component.isDraggable = false;
			StartCoroutine(WaitAndEnableDragging(DRAG_WAIT_TIME, component));
		}
	}

	protected override void OnCollisionEnter(Collision collision)
	{
		if (!hasTriggered)
		{
			if (collision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				hasTriggered = true;
				SoundManager.instance.PlaySound(collideBossSounds, base.transform.position, 1f);
				StartCoroutine(WaitAndBeep(0.2f));
				StartCoroutine(WaitAndExplode(explosionTime));
			}
			else
			{
				SoundManager.instance.PlaySound(collideWallSounds, base.transform.position, 1f);
			}
		}
		if ((bool)collision.contacts[0].otherCollider.GetComponent<WeaponScript>() && collision.contacts[0].otherCollider.GetComponent<WeaponScript>().weaponID == weaponID && collision.contacts[0].point.y > base.transform.position.y && (double)Vector3.Distance(collision.contacts[0].point, base.transform.position) < 0.2 && (double)Vector3.Distance(collision.contacts[0].point, collision.contacts[0].otherCollider.transform.position) < 0.2)
		{
			FixedJoint fixedJoint = base.gameObject.AddComponent<FixedJoint>();
			Vector3 position = base.transform.position;
			position.y += 0.11f;
			fixedJoint.anchor = position;
			fixedJoint.breakForce = 20f;
			fixedJoint.connectedBody = collision.contacts[0].otherCollider.GetComponent<Rigidbody>();
			addToTower(fixedJoint);
		}
	}

	private IEnumerator WaitAndBeep(float seconds)
	{
		yield return new WaitForSeconds(seconds);
		SoundManager.instance.PlaySound(beepSound, base.gameObject.transform.position, 0.5f);
	}

	protected override IEnumerator WaitAndExplode(float seconds)
	{
		yield return new WaitForSeconds(seconds);
		DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.gameObject.transform.position);
	}

	protected void addToTower(FixedJoint iFixedJoint)
	{
		bool flag = true;
		int num = 0;
		while (flag)
		{
			if (theTower[num] == null)
			{
				theTower[num] = iFixedJoint;
				flag = false;
			}
			if (num < 6)
			{
				num++;
			}
			else
			{
				flag = false;
			}
		}
	}

	protected void checkTowerComplete()
	{
		bool flag = true;
		FixedJoint[] array = theTower;
		foreach (FixedJoint fixedJoint in array)
		{
			if (fixedJoint == null)
			{
				flag = false;
			}
		}
		if (!flag)
		{
			return;
		}
		float num = 0f;
		for (int j = 0; j < theTower.Length - 2; j++)
		{
			int num2 = j + 1;
			for (; j < theTower.Length - 1; j++)
			{
				float num3 = Vector3.Distance(theTower[j].gameObject.transform.position, theTower[num2].gameObject.transform.position);
				if (num3 > num)
				{
					num = num3;
				}
			}
		}
		if ((double)num < 0.7)
		{
			flag = false;
			MonoBehaviour.print("Fail on teh distace");
		}
		if (!flag)
		{
		}
	}
}
