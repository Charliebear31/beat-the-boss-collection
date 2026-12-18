using UnityEngine;

public class HammerOfDawnWeaponScript : WeaponScript
{
	public GameObject BeamPS;

	protected override void Start()
	{
		base.Start();
		Vector3 position = theTransform.position;
		position.x += 0.08f * Random.Range(-1f, 1f);
		position.y = PlayScene.instance.getStageRoofY() - 0.1f;
		theTransform.position = position;
		base.rigidbody.velocity = new Vector3(0f, -10f, 0f);
		if (BeamPS != null)
		{
			PlayScene.instance.InstantiateManagedGO(BeamPS, position, Quaternion.identity);
		}
	}

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		Object.Destroy(base.gameObject);
	}
}
