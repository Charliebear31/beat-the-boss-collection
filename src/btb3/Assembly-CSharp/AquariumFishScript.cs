using System;
using System.Collections;
using UnityEngine;

public class AquariumFishScript : MonoBehaviour
{
	public DetonatableObjectScript detonateScript;

	protected float max_X;

	protected void Start()
	{
		max_X = PlayScene.instance.mainCamera.aspect * PlayScene.instance.mainCamera.orthographicSize + 0.5f;
		if (detonateScript != null)
		{
			DetonatableObjectScript detonatableObjectScript = detonateScript;
			detonatableObjectScript.detonateCall = (DetonatableObjectScript.DetonateCall)Delegate.Combine(detonatableObjectScript.detonateCall, new DetonatableObjectScript.DetonateCall(SwimAway));
		}
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		GunWeaponScript component = iCollider.GetComponent<GunWeaponScript>();
		if (component != null)
		{
			SwimAway();
		}
	}

	protected void SwimAway()
	{
		if (detonateScript != null)
		{
			DetonatableObjectScript detonatableObjectScript = detonateScript;
			detonatableObjectScript.detonateCall = (DetonatableObjectScript.DetonateCall)Delegate.Remove(detonatableObjectScript.detonateCall, new DetonatableObjectScript.DetonateCall(SwimAway));
		}
		GetComponent<Collider>().enabled = false;
		GHTool.StopAnimation(base.gameObject);
		Vector3 localPosition = base.transform.localPosition;
		if (base.transform.localScale.x < 0f)
		{
			localPosition.x = max_X;
		}
		else
		{
			localPosition.x = 0f - max_X;
		}
		float num = Mathf.Abs(localPosition.x - base.transform.localPosition.x) * 0.5f;
		GHTool.MoveTo(base.gameObject, localPosition, num);
		StartCoroutine(ResetFish(num));
	}

	private IEnumerator ResetFish(float time)
	{
		yield return new WaitForSeconds(time);
		if (detonateScript != null)
		{
			DetonatableObjectScript detonatableObjectScript = detonateScript;
			detonatableObjectScript.detonateCall = (DetonatableObjectScript.DetonateCall)Delegate.Combine(detonatableObjectScript.detonateCall, new DetonatableObjectScript.DetonateCall(SwimAway));
		}
		if (GetComponent<Collider>() != null)
		{
			GetComponent<Collider>().enabled = true;
		}
		base.gameObject.SetActive(value: false);
	}
}
