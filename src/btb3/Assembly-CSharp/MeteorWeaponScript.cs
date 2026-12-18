using UnityEngine;

public class MeteorWeaponScript : WeaponScript
{
	public GameObject[] MeteorChunkPrefab;

	public bool ScreenShake = true;

	private float explodeY;

	private bool hasExploded;

	protected override void Start()
	{
		base.Start();
		explodeY = PlayScene.instance.getStageFloorY() + base.gameObject.GetComponent<SphereCollider>().radius;
		GetComponent<Rigidbody>().angularVelocity = Vector3.back * Random.Range(-10f, 10f);
	}

	protected override void Update()
	{
		base.Update();
		if (theTransform.position.y <= explodeY && !hasExploded)
		{
			SoundManager.instance.PlaySound(collideWallSounds, theTransform.position);
			DoExplosion(GetExplosionPrefabOnWall(), explosionForce, explosionTorque, explosionRadius, explosionUpwardMult, theTransform.position);
			hasExploded = true;
		}
	}

	public void SetScale(float scale)
	{
		base.transform.localScale *= scale;
		for (int i = 0; i <= 1; i++)
		{
			damage[i] *= scale;
			coinsPerHit[i] *= scale;
		}
		explosionTorque *= scale;
		explosionForce *= scale;
		explosionRadius *= scale;
		ParticleSystem[] componentsInChildren = base.gameObject.GetComponentsInChildren<ParticleSystem>();
		if (componentsInChildren != null)
		{
			ParticleSystem[] array = componentsInChildren;
			foreach (ParticleSystem particleSystem in array)
			{
				particleSystem.startSize *= scale;
				particleSystem.startLifetime *= scale;
			}
		}
	}

	protected override void DoExplosion(GameObject iExplosionPrefab, float iForce, float iTorque, float iRadius, float iUpwardMult, Vector3 iPosition)
	{
		int num = ((base.transform.localScale.x != 1f) ? 3 : 5);
		for (int i = 0; i < num; i++)
		{
			Vector3 vector = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0f, 0.2f), 0f);
			Quaternion rotation = Quaternion.Euler(0f, 0f, Random.Range(0, 360));
			GameObject gameObject = Object.Instantiate(MeteorChunkPrefab[Random.Range(0, MeteorChunkPrefab.Length)], iPosition + vector, rotation);
			MeteorChunkWeaponScript component = gameObject.GetComponent<MeteorChunkWeaponScript>();
			if (component != null && isCustomizable)
			{
				component.SetSkin(currentSkin);
			}
		}
		base.DoExplosion(iExplosionPrefab, iForce, iTorque, iRadius, iUpwardMult, iPosition);
		if (ScreenShake)
		{
			PlayScene.instance.mainCameraScript.shakeCamera(0.2f, 0.025f);
		}
		DestroyWeapon();
	}

	public override void DestroyWeapon()
	{
		ParticleSystem[] componentsInChildren = base.gameObject.GetComponentsInChildren<ParticleSystem>();
		ParticleSystem[] array = componentsInChildren;
		foreach (ParticleSystem particleSystem in array)
		{
			particleSystem.transform.parent = null;
			particleSystem.enableEmission = false;
		}
		base.DestroyWeapon();
	}
}
