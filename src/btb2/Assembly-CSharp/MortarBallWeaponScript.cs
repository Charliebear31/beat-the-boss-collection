using UnityEngine;

public class MortarBallWeaponScript : ArrowWeaponScript
{
	public GameObject mortarBreaksIntoPrefab;

	public int[] numberOfBreaksInto = new int[2] { 3, 5 };

	public float angleOfSpread = 30f;

	protected override void OnCollisionEnter(Collision iCollision)
	{
		base.OnCollisionEnter(iCollision);
		float num = (0f - angleOfSpread) * (float)numberOfBreaksInto[base.weaponLevelInInt] / 2f;
		Vector3 vector = Vector3.up * 0.5f;
		if (mortarBreaksIntoPrefab != null)
		{
			for (int i = 0; i < numberOfBreaksInto[base.weaponLevelInInt]; i++)
			{
				Vector3 vector2 = vector;
				Quaternion quaternion = Quaternion.AngleAxis(num, Vector3.forward);
				vector2 = quaternion * vector2;
				GameObject gameObject = Object.Instantiate(mortarBreaksIntoPrefab, base.transform.position + vector2 * 0.5f, base.transform.rotation) as GameObject;
				gameObject.GetComponent<WeaponScript>().InitWeaponScript(base.transform.position + vector2 * 0.5f, base.weaponLevelInInt);
				gameObject.rigidbody.AddForce(base.transform.position + vector2 * 200f - base.transform.position, ForceMode.Acceleration);
				num += angleOfSpread;
			}
		}
	}
}
