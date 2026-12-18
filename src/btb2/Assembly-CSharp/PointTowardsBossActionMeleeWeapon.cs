using System.Collections;
using UnityEngine;

public class PointTowardsBossActionMeleeWeapon : SwordActionMeleeWeaponScript
{
	public float minDistanceAwayToRotate = 0.3f;

	public bool flipWeaponAction = true;

	protected bool onRight;

	protected float flipCoolDownTimer;

	public float flipCoolDownTime = 0.3f;

	public bool aimForBody = true;

	protected override void Start()
	{
		base.Start();
		StartCoroutine(flipCoolDownTimerEnum(flipCoolDownTime));
	}

	protected IEnumerator flipCoolDownTimerEnum(float delay)
	{
		while (true)
		{
			yield return new WaitForSeconds(delay);
			flipCoolDownTime -= delay;
		}
	}

	protected override void OnDragBegin()
	{
		IsBeingDragged = true;
		base.rigidbody.constraints = (RigidbodyConstraints)120;
	}

	protected override void OnDragMoved()
	{
		GameObject gameObject = PlayScene.instance.GetBoss().head.gameObject;
		Vector3 forward = ((!aimForBody) ? gameObject.transform.position : (gameObject.transform.position - new Vector3(0f, 0.4f, 0f))) - base.transform.position;
		Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
		rotation.x = 0f;
		rotation.y = 0f;
		if (!(forward.sqrMagnitude > minDistanceAwayToRotate) || !useRotationAction)
		{
			return;
		}
		base.transform.rotation = rotation;
		if (!flipWeaponAction)
		{
			return;
		}
		if (base.transform.position.x > gameObject.transform.position.x)
		{
			if (onRight && flipCoolDownTimer <= 0f)
			{
				onRight = false;
				Vector3 localScale = base.transform.localScale;
				localScale.x *= -1f;
				base.transform.localScale = localScale;
				flipCoolDownTimer = flipCoolDownTime;
			}
		}
		else if (!onRight && flipCoolDownTimer <= 0f)
		{
			onRight = true;
			Vector3 localScale2 = base.transform.localScale;
			localScale2.x *= -1f;
			base.transform.localScale = localScale2;
			flipCoolDownTimer = flipCoolDownTime;
		}
	}
}
