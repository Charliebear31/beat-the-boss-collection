using System;
using UnityEngine;

public class SharpyWeaponScript : SlashWeaponScript
{
	private ParticleSystem ps;

	private bool isBeingDragged;

	private bool isPlayingSound;

	public AudioClip[] slashSounds;

	protected override void Start()
	{
		base.Start();
		ps = base.gameObject.GetComponent<ParticleSystem>();
		if (ps == null)
		{
			Debug.LogError("No Particle System Found");
		}
		else
		{
			ps.enableEmission = false;
		}
		SoundManager.endOfSoundClipDelegate = (SoundManager.EndOfSoundClipDelegate)Delegate.Combine(SoundManager.endOfSoundClipDelegate, new SoundManager.EndOfSoundClipDelegate(PlayNextSound));
		isPlayingSound = false;
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		SoundManager.endOfSoundClipDelegate = (SoundManager.EndOfSoundClipDelegate)Delegate.Remove(SoundManager.endOfSoundClipDelegate, new SoundManager.EndOfSoundClipDelegate(PlayNextSound));
	}

	protected override void Update()
	{
		base.Update();
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		if (iCollision.gameObject.tag == "BodyPart")
		{
			SendBossDamage(iCollision);
		}
		if (!GameModel.IsRatedR())
		{
		}
	}

	public override void DoSlash(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos)
	{
		if (!isBeingDragged)
		{
			ps.enableEmission = true;
			isBeingDragged = true;
			if (!isPlayingSound)
			{
				SoundManager.instance.PlaySound(slashSounds, base.gameObject);
				isPlayingSound = true;
			}
		}
		Vector3 b = iEndedPos;
		b.z = ((!weaponInFrontOfBoss) ? (-0.48f) : (-0.54f));
		base.gameObject.transform.position = Vector3.Lerp(base.gameObject.transform.position, b, 0.5f);
	}

	public override void DoneSlash()
	{
		ps.enableEmission = false;
		isBeingDragged = false;
	}

	private void PlayNextSound(string iClipName, int iIntanceID)
	{
		if (iIntanceID == base.gameObject.GetInstanceID())
		{
			if (isBeingDragged)
			{
				SoundManager.instance.PlaySound(slashSounds, base.gameObject);
			}
			else
			{
				isPlayingSound = false;
			}
		}
	}
}
