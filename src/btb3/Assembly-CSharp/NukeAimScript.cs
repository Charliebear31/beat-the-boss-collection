using System.Collections;
using UnityEngine;

public class NukeAimScript : MonoBehaviour
{
	public float timer;

	public bool isAiming;

	private Transform headTransform;

	private Transform theTransform;

	public Transform circle1;

	public Transform circle2;

	public Transform circle3;

	private float circle1RotateSpeed = -50f;

	private float circle2RotateSpeed = 50f;

	private float circle3RotateSpeed = -50f;

	public Transform aim1;

	public Transform aim2;

	public Transform aim3;

	private float launchDuration = 3.5f;

	private float aimMoveSpeed = 50f;

	private Vector3 aim1BeginPos;

	private Vector3 aim1EndPos = new Vector3(0f, 0.156f, 0f);

	private float aimDistance = 1.6f;

	public tk2dSprite[] allCounters;

	private Vector3 aim2BeginPos;

	private Vector3 aim2EndPos = new Vector3(-0.1392911f, -0.08041987f, 0f);

	private Vector3 aim3BeginPos;

	private Vector3 aim3EndPos = new Vector3(0.1374825f, -0.07937548f, 0f);

	public tk2dSprite[] allSprites;

	private void Start()
	{
		theTransform = base.transform;
		aim1BeginPos = new Vector3(0f, aimDistance - aim1EndPos.y, 0f);
		aim3BeginPos = new Vector3(aimDistance * 0.8660254f, aimDistance * -0.5f, 0f);
		aim3BeginPos -= aim3EndPos;
		aim2BeginPos = aim3BeginPos;
		aim2BeginPos.x *= -1f;
		for (int i = 0; i < allSprites.Length; i++)
		{
			if (!(allSprites[i] == null))
			{
				Color color = allSprites[i].color;
				color.a = 0f;
				allSprites[i].color = color;
			}
		}
		aim1.position = aim1BeginPos;
		aim2.position = aim2BeginPos;
		aim3.position = aim3BeginPos;
	}

	private void Update()
	{
		FollowHeadTransform();
		if (isAiming)
		{
			if (timer >= launchDuration)
			{
				timer = launchDuration;
			}
			else
			{
				timer += Time.deltaTime;
			}
		}
		else if (timer <= 0f)
		{
			timer = 0f;
		}
		else
		{
			timer -= Time.deltaTime;
		}
		float num = 1f;
		if (!isAiming)
		{
			num = -1f;
		}
		circle1.Rotate(new Vector3(0f, 0f, circle1RotateSpeed * Time.deltaTime * num));
		circle2.Rotate(new Vector3(0f, 0f, circle2RotateSpeed * Time.deltaTime * num));
		circle3.Rotate(new Vector3(0f, 0f, circle3RotateSpeed * Time.deltaTime * num));
		aim1.localPosition = aim1BeginPos + (aim1EndPos - aim1BeginPos) * timer / launchDuration;
		aim2.localPosition = aim2BeginPos + (aim2EndPos - aim2BeginPos) * timer / launchDuration;
		aim3.localPosition = aim3BeginPos + (aim3EndPos - aim3BeginPos) * timer / launchDuration;
		SetOpacity(Time.deltaTime);
	}

	public void StartAiming(Transform iHeadTransform)
	{
		headTransform = iHeadTransform;
		isAiming = true;
		if (Random.value < 0.8f)
		{
			PlayScene.instance.GetBoss().SetBossExpression(BossExpression.Sad);
		}
		else if (!PlayScene.instance.GetBoss().IsBossDead())
		{
			PlayScene.instance.GetBoss().SetBossExpressionWithSound(BossExpression.Rage, BossSound.LongLaugh);
		}
	}

	private void FollowHeadTransform()
	{
		if (headTransform != null)
		{
			Vector3 position = headTransform.position;
			position.z = -0.7f;
			theTransform.position = position;
		}
	}

	public void StopAiming()
	{
		isAiming = false;
		PlayScene.instance.GetBoss().SetBossExpression(BossExpression.Normal);
	}

	public IEnumerator StopAimingSoon(float iTime)
	{
		yield return new WaitForSeconds(iTime);
		StopAiming();
	}

	private void SetOpacity(float iDeltaTime)
	{
		float num = 0.5f;
		num *= iDeltaTime;
		if (isAiming)
		{
			for (int i = 0; i < allSprites.Length; i++)
			{
				if (!(allSprites[i] == null))
				{
					Color color = allSprites[i].color;
					color.a += num;
					float num2 = 0.9f;
					if (color.a > num2)
					{
						color.a = num2;
					}
					allSprites[i].color = color;
				}
			}
		}
		else
		{
			for (int j = 0; j < allSprites.Length; j++)
			{
				if (!(allSprites[j] == null))
				{
					Color color2 = allSprites[j].color;
					color2.a -= num;
					if (color2.a < 0f)
					{
						color2.a = 0f;
					}
					allSprites[j].color = color2;
				}
			}
		}
		for (int k = 0; k < allCounters.Length; k++)
		{
			if (!(allCounters[k] == null))
			{
				int num3 = allCounters.Length;
				if ((float)k >= timer / launchDuration * (float)num3)
				{
					allCounters[k].color = GHConst.COLOR_HIDDEN;
				}
				else if (isAiming)
				{
					allCounters[k].color = GHConst.COLOR_REGULAR;
				}
			}
		}
	}
}
