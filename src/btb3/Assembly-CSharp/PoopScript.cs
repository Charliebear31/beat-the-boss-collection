using System;
using System.Collections;
using UnityEngine;

public class PoopScript : MonoBehaviour
{
	public AudioClip collideSound;

	public GameObject[] poopRemains;

	public GameObject poopCollidePS;

	protected bool attached;

	protected bool attachedToBoss;

	public bool playLaughSound = true;

	protected void Start()
	{
		DetonatableObjectScript component = base.gameObject.GetComponent<DetonatableObjectScript>();
		component.detonateCall = (DetonatableObjectScript.DetonateCall)Delegate.Combine(component.detonateCall, new DetonatableObjectScript.DetonateCall(DetonationExplosion));
	}

	protected virtual void OnCollisionEnter(Collision iCollision)
	{
		if (!attached)
		{
			base.transform.parent = iCollision.transform;
			UnityEngine.Object.Destroy(base.transform.GetComponent<Rigidbody>());
			GetComponent<Collider>().isTrigger = true;
			attached = true;
			if (iCollision.gameObject.tag == GHConst.TAG_BODY_PART)
			{
				attachedToBoss = true;
				PlayScene.instance.GetBoss().PlaySurpriseAction();
			}
		}
		if (collideSound != null)
		{
			SoundManager.instance.PlaySound(collideSound, iCollision.transform.position);
		}
	}

	protected virtual void OnTriggerEnter(Collider iCollider)
	{
		bool flag = false;
		bool flag2 = false;
		if (iCollider.gameObject.tag == GHConst.TAG_BODY_PART)
		{
			flag = true;
			StartCoroutine(spinBoss());
		}
		else if (attachedToBoss && iCollider.gameObject.name == "BottomWall")
		{
			flag = true;
			flag2 = true;
			StartCoroutine(spinBoss());
		}
		if (!flag)
		{
			return;
		}
		GameObject gameObject = null;
		if (poopRemains.Length > 0)
		{
			gameObject = UnityEngine.Object.Instantiate(poopRemains[UnityEngine.Random.Range(0, poopRemains.Length)], GHConst.POS_OFF_SCREEN, Quaternion.identity);
		}
		if (gameObject != null)
		{
			float num = 0f;
			if (iCollider.gameObject.name.Contains("head") || flag2)
			{
				PlayScene.instance.GetCurrentBoss().AttachToBoss(gameObject, PlayScene.instance.GetCurrentBoss().head.gameObject);
				num = 0.15f;
			}
			else
			{
				PlayScene.instance.GetCurrentBoss().AttachToBoss(gameObject, iCollider.gameObject);
				num = 0.1f;
			}
			gameObject.transform.localPosition = new Vector3(UnityEngine.Random.Range(0f - num, num), UnityEngine.Random.Range(0f - num, num), -0.01f);
			gameObject.transform.Rotate(Vector3.forward, UnityEngine.Random.Range(0f, 360f));
		}
		if (poopCollidePS != null)
		{
			PlayScene.instance.InstantiateManagedGO(poopCollidePS, base.transform.position, Quaternion.identity);
		}
		UnityEngine.Object.Destroy(base.gameObject);
	}

	private IEnumerator spinBoss()
	{
		Transform bossBodyT = PlayScene.instance.GetBossBodyTransform();
		float ftMultiplier = 1f;
		if (bossBodyT.GetComponent<Rigidbody>().angularVelocity.z < 0f)
		{
			ftMultiplier = -1f;
		}
		if (!(bossBodyT.GetComponent<Rigidbody>().velocity.y > 2f) && !(Mathf.Abs(bossBodyT.GetComponent<Rigidbody>().angularVelocity.z) > 5f))
		{
			bossBodyT.GetComponent<Rigidbody>().AddExplosionForce(1f, bossBodyT.position, 1f, 1f, ForceMode.VelocityChange);
			bossBodyT.GetComponent<Rigidbody>().AddTorque(0f, 0f, 500f * ftMultiplier, ForceMode.VelocityChange);
			yield return null;
		}
	}

	protected void DetonationExplosion()
	{
		if (poopCollidePS != null)
		{
			Vector3 position = base.transform.position;
			position.z = -1.7f;
			PlayScene.instance.InstantiateManagedGO(poopCollidePS, position, Quaternion.identity);
		}
		if (poopRemains.Length > 0)
		{
			PlayScene.instance.mainCameraScript.AddRemainsToCamera(poopRemains[UnityEngine.Random.Range(0, poopRemains.Length)], base.transform.position, 0.3f, Quaternion.identity, 360f, Vector3.one * 2f, 0.7f);
		}
		UnityEngine.Object.Destroy(base.gameObject);
	}
}
