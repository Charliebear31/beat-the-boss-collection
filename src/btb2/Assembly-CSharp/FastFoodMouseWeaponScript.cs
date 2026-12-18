using System.Collections;
using UnityEngine;

public class FastFoodMouseWeaponScript : WeaponScript
{
	public Vector3 startPosition = Vector3.zero;

	public Vector3 endPosition = Vector3.zero;

	protected override void Start()
	{
		base.Start();
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			endPosition = new Vector3(1.2f, -1.092f, -0.54f);
		}
		startPosition = base.transform.position;
		startPosition.z = -0.54f;
		endPosition.z = -0.54f;
		base.transform.position = startPosition;
		StartCoroutine(runAndAttack(3, 1.6f));
	}

	protected IEnumerator runAndAttack(int iterations, float moveTime)
	{
		bool attackFlag = false;
		for (int i = 0; i < iterations; i++)
		{
			Vector3 moveby = 0.1f * (endPosition - base.transform.position);
			for (int k = 1; k < 11; k++)
			{
				if (attackFlag)
				{
					GHTool.MoveTo(base.gameObject, base.transform.position + moveby + Vector3.up * -0.4f, moveTime / 10f);
					GHTool.RotateTo(base.gameObject, Vector3.zero, moveTime / 10f);
					attackFlag = false;
				}
				else if (Mathf.Abs(base.transform.position.x - PlayScene.instance.GetCurrentBoss().body.gameObject.transform.position.x) < 0.5f)
				{
					GHTool.MoveTo(base.gameObject, base.transform.position + moveby + Vector3.up * 0.4f, moveTime / 10f);
					GHTool.RotateTo(base.gameObject, Vector3.forward * 45f, moveTime / 10f);
					attackFlag = true;
				}
				else
				{
					GHTool.MoveTo(base.gameObject, base.transform.position + moveby, moveTime / 10f);
				}
				yield return new WaitForSeconds(moveTime / 10f);
			}
			Vector3 newScale2 = base.transform.localScale;
			newScale2.x *= -1f;
			base.transform.localScale = newScale2;
			GHTool.PlaySound(creationSounds, base.transform.position);
			for (int j = 1; j < 11; j++)
			{
				if (attackFlag)
				{
					GHTool.MoveTo(base.gameObject, base.transform.position - moveby + Vector3.up * -0.4f, moveTime / 10f);
					GHTool.RotateTo(base.gameObject, Vector3.zero, moveTime / 10f);
					attackFlag = false;
				}
				else if (Mathf.Abs(base.transform.position.x - PlayScene.instance.GetCurrentBoss().body.gameObject.transform.position.x) < 0.5f)
				{
					GHTool.MoveTo(base.gameObject, base.transform.position - moveby + Vector3.up * 0.4f, moveTime / 10f);
					GHTool.RotateTo(base.gameObject, Vector3.forward * -45f, moveTime / 10f);
					attackFlag = true;
				}
				else
				{
					GHTool.MoveTo(base.gameObject, base.transform.position - moveby, moveTime / 10f);
				}
				yield return new WaitForSeconds(moveTime / 10f);
			}
			newScale2 = base.transform.localScale;
			newScale2.x *= -1f;
			base.transform.localScale = newScale2;
			GHTool.PlaySound(creationSounds, base.transform.position);
		}
		GHTool.MoveBy(base.gameObject, Vector3.up * 0.15f + Vector3.right * 0.06f, 0.14f);
		GHTool.ScaleTo(base.gameObject, new Vector3(0.4f, 0.6f, 1f), 0.14f);
		yield return new WaitForSeconds(0.14f);
		DestroyWeapon();
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		hasCollided = false;
	}
}
