using UnityEngine;

public class BallsWeaponScript : FruitWeaponScript
{
	public PhysicMaterial[] bouncyMaterials;

	public AudioClip[] randomNonExplosionCollideSound;

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		int num = randomImageIndex;
		if (num >= 0)
		{
			MonoBehaviour.print("ballindex: " + num);
			int num2 = 3;
			if (num == num2)
			{
				CapsuleCollider capsuleCollider = base.gameObject.AddComponent<CapsuleCollider>();
				capsuleCollider.radius = 0.23f;
				capsuleCollider.height = 0.8f;
				capsuleCollider.direction = 0;
			}
			else
			{
				base.gameObject.AddComponent<SphereCollider>();
			}
			base.gameObject.collider.material = bouncyMaterials[num];
			if (collideWallSounds != null && collideWallSounds.Length >= 1)
			{
				nonExplosionCollideSound[0] = randomNonExplosionCollideSound[num];
			}
		}
	}

	protected override void Update()
	{
		base.Update();
	}
}
