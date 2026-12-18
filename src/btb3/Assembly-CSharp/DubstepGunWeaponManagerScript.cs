using System;
using System.Collections;
using UnityEngine;

public class DubstepGunWeaponManagerScript : GunWeaponManager
{
	private float songBPM = 100f;

	private bool bowSqueeWubWubWub;

	public float[] dubBPMs = new float[2];

	public float[] startWubDelay = new float[2];

	public AudioClip[] dubIntros = new AudioClip[2];

	public AudioClip[] dubSongs = new AudioClip[2];

	private float[] timing = new float[11]
	{
		1f, 0.5f, 0.5f, 0.5f, 0.5f, 1f, 1f, 1f, 1f, 1f,
		1f
	};

	private int timingCount;

	private Vector3 lastEndPos = default(Vector3);

	private AudioSource currentAudio;

	public GenericLWFScript dubGunLWF;

	protected override void Start()
	{
		base.Start();
		if (dubGunLWF != null)
		{
			GenericLWFSprite lwfSprite = dubGunLWF.lwfSprite;
			lwfSprite.animationCompleteDelegate = (LWFSprite.LWFAnimationCompleteDelegate)Delegate.Combine(lwfSprite.animationCompleteDelegate, new LWFSprite.LWFAnimationCompleteDelegate(AnimationCompleteDelegate));
		}
	}

	public override void WeaponManagerAction(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, TouchType iTouchType)
	{
		bool flag = !bowSqueeWubWubWub && coolDownTimer <= 0f;
		lastEndPos = iEndedPos;
		if (!boss)
		{
			boss = PlayScene.instance.GetBoss();
		}
		switch (iTouchType)
		{
		case TouchType.OnBegan:
		{
			weaponActive = true;
			bowSqueeWubWubWub = true;
			timingCount = 0;
			Vector3 vector = Vector3.zero;
			if (boss != null)
			{
				vector = (boss.head.transform.position - iBeganPos).normalized;
			}
			Vector3 position = iBeganPos + vector * 0.3f;
			if (isGunInFrontOfBoss)
			{
				position.z = -0.54f;
			}
			else
			{
				position.z = -0.48f;
			}
			theTransform.position = position;
			recoilOrigin = theTransform.localPosition;
			StartCoroutine("WubWub");
			if (dubGunLWF != null)
			{
				dubGunLWF.lwfSprite.PlayClipOnce(0, 93);
			}
			if (boss != null)
			{
				RotateLauncher(theTransform.position - boss.head.transform.position);
				flipScale = 1f;
				if (boss.head.transform.position.x < theTransform.position.x)
				{
					flipScale = -1f;
				}
				Vector3 localScale = theTransform.localScale;
				theTransform.localScale = new Vector3(flipScale * Mathf.Abs(localScale.x), localScale.y, localScale.z);
			}
			initialAutoFireTimer = coolDownInitialAutoFire;
			break;
		}
		case TouchType.OnMoved:
		{
			Vector3 aimPosition = iEndedPos - theTransform.position;
			RotateLauncher(aimPosition);
			break;
		}
		case TouchType.OnEnded:
			StopCoroutine("WubWub");
			StopCoroutine("LoopTheWubz");
			if (currentAudio != null)
			{
				currentAudio.Stop();
				currentAudio = null;
			}
			if (allowManualFiring && coolDownTimer <= 0f)
			{
				bowSqueeWubWubWub = true;
			}
			break;
		}
		if (iTouchType == TouchType.OnEnded)
		{
			recoilStart = -1f;
			theTransform.position = GHConst.POS_OFF_SCREEN;
			weaponActive = false;
			bowSqueeWubWubWub = true;
		}
	}

	public void AnimationCompleteDelegate(int startFrame, int endFrame)
	{
		dubGunLWF.lwfSprite.PlayLoopedClip(94, 8);
	}

	public IEnumerator WubWub()
	{
		currentAudio = SoundManager.instance.PlaySound(dubIntros[0]);
		yield return new WaitForSeconds(startWubDelay[0]);
		StartCoroutine("LoopTheWubz");
		while (bowSqueeWubWubWub)
		{
			if (recoilDist.Length > 0 && recoilTime.Length > 0)
			{
				DoRecoil(lastEndPos - theTransform.position);
			}
			CreateWeapon(null, theTransform.position, lastEndPos, launchForce, TouchType.OnMoved);
			if (dubGunLWF != null)
			{
				dubGunLWF.lwfSprite.PlayClipOnce(103, 41);
			}
			int index = timingCount % (timing.Length - 1);
			float nextDelay = 60f / dubBPMs[0] * timing[index];
			timingCount++;
			PlayScene.instance.mainCameraScript.ZoomToSize(0.96f, nextDelay / 4f, 0f, nextDelay / 4f);
			yield return new WaitForSeconds(nextDelay);
		}
	}

	public IEnumerator LoopTheWubz()
	{
		while (true)
		{
			currentAudio = SoundManager.instance.PlaySound(dubSongs[0]);
			float clipLength2 = (float)dubSongs[0].samples * (1f / (float)dubSongs[0].frequency);
			clipLength2 -= 0.08f;
			yield return new WaitForSeconds(clipLength2);
		}
	}
}
