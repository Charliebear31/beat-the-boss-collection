using System.Collections;
using UnityEngine;

public class TadPoleWeaponScript : WeaponScript
{
	public enum PunchType
	{
		Up,
		Straight,
		Down
	}

	protected PunchType punchType = PunchType.Straight;

	public float adjustmentForce = 750f;

	protected Vector3 adjustmentDirection = Vector3.zero;

	private bool invert;

	private bool image1 = true;

	public string image1Name;

	public string image2Name;

	public GameObject whiteImage;

	protected virtual void FixedUpdate()
	{
		if (punchType != PunchType.Straight)
		{
			float num = adjustmentForce * Time.deltaTime;
			base.gameObject.GetComponent<Rigidbody>().AddForce(adjustmentDirection * num, ForceMode.Acceleration);
			if (base.gameObject.GetComponent<Rigidbody>().velocity != Vector3.zero)
			{
				Quaternion rotation = Quaternion.LookRotation(base.gameObject.GetComponent<Rigidbody>().velocity, new Vector3(0f, 0f, -1f));
				rotation.x = 0f;
				rotation.y = 0f;
				base.gameObject.transform.rotation = rotation;
			}
		}
	}

	public override void InitWeaponScript(Vector3 iWeaponPosition, int iWeaponLevel)
	{
		base.InitWeaponScript(iWeaponPosition, iWeaponLevel);
		if (iWeaponPosition.x > PlayScene.instance.GetBoss().head.transform.position.x)
		{
			Vector3 localScale = base.transform.localScale;
			localScale.x *= -1f;
			base.transform.localScale = localScale;
			invert = true;
		}
		StartCoroutine(Wiggle());
	}

	public void setPunchType(PunchType punch)
	{
		punchType = punch;
		tk2dSprite componentInChildren = GetComponentInChildren<tk2dSprite>();
		bool flag = false;
		switch (punch)
		{
		case PunchType.Up:
			explosionUpwardMult *= -1f;
			if (!invert)
			{
				flag = true;
				explosionUpwardMult *= -1f;
			}
			break;
		case PunchType.Straight:
			explosionUpwardMult = 0f;
			if ((double)Random.value < 0.5)
			{
				flag = true;
			}
			break;
		default:
			if (invert)
			{
				flag = true;
				explosionUpwardMult *= -1f;
			}
			break;
		}
	}

	public void setAdjustmentDirection(Vector3 targetVector, Vector3 launchVector)
	{
		adjustmentDirection.x = targetVector.y * -1f;
		adjustmentDirection.y = targetVector.x;
		if (targetVector.x * launchVector.y > targetVector.y * launchVector.x)
		{
			adjustmentDirection *= -1f;
		}
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			GetComponent<Collider>().enabled = false;
			SoundManager.instance.PlaySound(collideBossSounds, theTransform.position);
			SendBossDamage(iCollider.gameObject.GetComponent<BodyPart>());
			DoExplosion(GetExplosionPrefabOnBoss(), explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
		}
	}

	protected IEnumerator Wiggle()
	{
		while (true)
		{
			yield return new WaitForSeconds(0.1f);
			if (image1)
			{
				GHTool.ChangeSprite(base.gameObject, image2Name);
				if (whiteImage != null)
				{
					GHTool.ChangeSprite(whiteImage, image2Name);
				}
				image1 = false;
			}
			else
			{
				GHTool.ChangeSprite(base.gameObject, image1Name);
				if (whiteImage != null)
				{
					GHTool.ChangeSprite(whiteImage, image1Name);
				}
				image1 = true;
			}
		}
	}
}
