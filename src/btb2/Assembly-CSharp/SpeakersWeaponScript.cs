using System.Collections;
using UnityEngine;

public class SpeakersWeaponScript : WeaponScript
{
	public AudioClip[] musics;

	protected DraggableObject dragger;

	protected AudioRepeatScript repeater;

	public bool useVibrate;

	public float waitColliderTime = 0.5f;

	protected bool isPlayingMusic;

	public float musicPlayTime = 10f;

	public float[] timeBetweenExplosions = new float[2] { 0.5f, 0.5f };

	public GameObject destroyPS;

	protected override void Start()
	{
		base.Start();
		dragger = base.gameObject.GetComponent<DraggableObject>();
		if (dragger == null)
		{
			Debug.LogError("No dragger on spinning turret");
		}
		repeater = base.gameObject.GetComponent<AudioRepeatScript>();
		if (repeater == null)
		{
			Debug.LogError("No dragger on spinning turret");
		}
		base.collider.enabled = false;
		StartCoroutine(waitAndEnableCollider());
	}

	protected IEnumerator waitAndEnableCollider()
	{
		yield return new WaitForSeconds(waitColliderTime);
		base.collider.enabled = true;
	}

	protected override void Update()
	{
		base.Update();
		if (dragger.isBeingDragged && !isPlayingMusic)
		{
			startMusic();
		}
	}

	protected void startMusic()
	{
		isPlayingMusic = true;
		startSoundEffectPS();
		AudioClip audioClip = musics[Random.Range(0, musics.Length)];
		repeater.repeatSound = audioClip;
		repeater.repeateGap = audioClip.length;
		repeater.StartLoop();
		StartCoroutine(stopMusicAfter(musicPlayTime - musicPlayTime % audioClip.length));
		StartCoroutine(doExplosionsWhileMusicPlays());
		StartCoroutine(doSpeakerDance(0.3f));
	}

	protected void stopMusic()
	{
		isPlayingMusic = false;
		stopSoundEffectPS();
		repeater.StopLoop();
	}

	protected IEnumerator doExplosionsWhileMusicPlays()
	{
		while (isPlayingMusic)
		{
			DoExplosionWithDamage(explosionRadius, explosionForce, explosionUpwardMult, base.transform.position);
			if (useVibrate)
			{
				Handheld.Vibrate();
			}
			yield return new WaitForSeconds(timeBetweenExplosions[base.weaponLevelInInt]);
		}
	}

	public virtual void DoExplosionWithDamage(float iRadius, float iPower, float iUpwardMult, Vector3 iPosition)
	{
		if (!(explosionForce > 1f))
		{
			return;
		}
		Collider[] array = Physics.OverlapSphere(iPosition, iRadius);
		Collider[] array2 = array;
		foreach (Collider collider in array2)
		{
			if ((bool)collider)
			{
				BodyPart component = collider.gameObject.GetComponent<BodyPart>();
				if ((bool)component && component.bodyPartType == BodyPartType.Body)
				{
					SendBossDamage(component);
				}
				if ((bool)collider.rigidbody)
				{
					collider.rigidbody.AddExplosionForce(iPower, iPosition, iRadius, iUpwardMult);
				}
			}
		}
	}

	protected IEnumerator doSpeakerDance(float danceTime)
	{
		Vector3 newScale = base.transform.localScale;
		while (isPlayingMusic)
		{
			newScale.y += 0.1f;
			GHTool.ScaleTo(base.gameObject, newScale, danceTime);
			yield return new WaitForSeconds(danceTime);
			newScale.y -= 0.1f;
			GHTool.ScaleTo(base.gameObject, newScale, danceTime);
			yield return new WaitForSeconds(danceTime);
		}
	}

	protected IEnumerator stopMusicAfter(float time)
	{
		yield return new WaitForSeconds(time);
		stopMusic();
	}

	protected void startSoundEffectPS()
	{
		ParticleEmitter[] componentsInChildren = GetComponentsInChildren<ParticleEmitter>();
		ParticleEmitter[] array = componentsInChildren;
		foreach (ParticleEmitter particleEmitter in array)
		{
			particleEmitter.emit = true;
		}
	}

	protected void stopSoundEffectPS()
	{
		ParticleEmitter[] componentsInChildren = GetComponentsInChildren<ParticleEmitter>();
		ParticleEmitter[] array = componentsInChildren;
		foreach (ParticleEmitter particleEmitter in array)
		{
			particleEmitter.emit = false;
		}
	}

	public override void DestroyWeapon()
	{
		StartCoroutine(waitAndDestroy());
	}

	protected IEnumerator waitAndDestroy()
	{
		while (isPlayingMusic)
		{
			yield return new WaitForSeconds(0.1f);
		}
		PlayScene.instance.InstantiateManagedGO(destroyPS, base.transform.position, base.transform.rotation);
		base.DestroyWeapon();
	}
}
