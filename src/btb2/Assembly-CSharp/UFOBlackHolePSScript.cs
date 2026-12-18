using System.Collections;
using UnityEngine;

public class UFOBlackHolePSScript : WeaponScript
{
	public ParticleSystem blackHole;

	public ParticleSystem blackholeBeams;

	public ParticleSystem CosmicParts;

	public ParticleSystem CosmicSmoke;

	public ParticleSystem Cherenkov;

	public ParticleSystem InWaves;

	public ParticleSystem InWavesInitial;

	public tk2dSprite dimScreen;

	public AudioClip initialSound;

	public AudioRepeatScript audioRepeatScript;

	private bool startDimmingScreen;

	private bool startLightingScreen;

	private float dimScreenTimer = 6f;

	private float lightScreenTimer = 3f;

	private Color dimScreenColor;

	private Transform bossT;

	private float damageTimer;

	protected override void Start()
	{
		base.transform.parent = PlayScene.instance.mainCamera.transform;
		dimScreenColor = dimScreen.color;
		StartCoroutine(playAnimation());
	}

	protected override void Update()
	{
		if (bossT == null)
		{
			bossT = PlayScene.instance.GetBossBodyTransform();
		}
		if (startDimmingScreen)
		{
			bossT.rigidbody.AddForce((theTransform.position - bossT.position) * 100f, ForceMode.Acceleration);
		}
		if (startDimmingScreen && dimScreenColor.a < 1f)
		{
			dimScreenColor.a += Time.deltaTime / dimScreenTimer;
			dimScreen.color = dimScreenColor;
		}
		if (startLightingScreen && dimScreenColor.a > 0f)
		{
			dimScreenColor.a -= Time.deltaTime / lightScreenTimer;
			dimScreen.color = dimScreenColor;
		}
	}

	protected IEnumerator playAnimation()
	{
		Vector3 centerPOS = PlayScene.instance.mainCamera.transform.position;
		centerPOS.z = -0.7f;
		GHTool.MoveTo(base.gameObject, centerPOS, 2f);
		yield return new WaitForSeconds(3f);
		if (InWavesInitial != null && initialSound != null)
		{
			InWavesInitial.Emit(2);
			GHTool.PlaySound(initialSound, base.transform.position);
			yield return new WaitForSeconds(0.4f);
			InWavesInitial.Emit(2);
			GHTool.PlaySound(initialSound, base.transform.position);
			yield return new WaitForSeconds(0.4f);
			InWavesInitial.Emit(2);
			GHTool.PlaySound(initialSound, base.transform.position);
		}
		yield return new WaitForSeconds(1f);
		PlayScene.instance.mainCameraScript.shakeCamera(0.1f, 0.0002f);
		startDimmingScreen = true;
		if (audioRepeatScript != null)
		{
			audioRepeatScript.StartLoop();
		}
		if (blackholeBeams != null)
		{
			blackholeBeams.enableEmission = true;
		}
		if (CosmicParts != null)
		{
			CosmicParts.enableEmission = true;
		}
		if (InWaves != null)
		{
			InWaves.enableEmission = true;
		}
		if (blackHole != null)
		{
			blackHole.enableEmission = true;
		}
		yield return new WaitForSeconds(5f);
		if (blackholeBeams != null)
		{
			blackholeBeams.enableEmission = false;
		}
		if (CosmicParts != null)
		{
			CosmicParts.enableEmission = false;
		}
		if (InWaves != null)
		{
			InWaves.enableEmission = false;
		}
		if (blackHole != null)
		{
			blackHole.enableEmission = false;
		}
		if (Cherenkov != null)
		{
			Cherenkov.enableEmission = false;
		}
		if (CosmicSmoke != null)
		{
			CosmicSmoke.enableEmission = false;
		}
		yield return new WaitForSeconds(4f);
		startDimmingScreen = false;
		yield return new WaitForSeconds(1f);
		startLightingScreen = true;
		if (audioRepeatScript != null)
		{
			audioRepeatScript.StopLoop();
		}
		yield return new WaitForSeconds(5f);
		Object.Destroy(base.gameObject);
	}

	protected void OnTriggerStay(Collider iCollider)
	{
		if (!startDimmingScreen || !(iCollider.gameObject.tag == GHConst.TAG_BODY_PART))
		{
			return;
		}
		if (bossT == null)
		{
			bossT = PlayScene.instance.GetBossBodyTransform();
		}
		if (iCollider.name.Contains("body"))
		{
			if (damageTimer <= 0f)
			{
				SendBossDamage(iCollider);
				damageTimer = 0.5f;
			}
			else
			{
				damageTimer -= Time.deltaTime;
			}
			if (bossT.rigidbody.velocity.sqrMagnitude > 0f)
			{
				bossT.rigidbody.velocity *= 0.95f;
			}
			bossT.rigidbody.AddTorque(Vector3.forward * 30f, ForceMode.VelocityChange);
		}
	}
}
