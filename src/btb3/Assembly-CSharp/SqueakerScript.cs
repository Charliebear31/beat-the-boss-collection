using UnityEngine;

public class SqueakerScript : MonoBehaviour
{
	public SqueakyHammerWeaponScript hammer;

	public bool rightSqueaker;

	protected virtual void OnCollisionEnter(Collision iCollision)
	{
		if (hammer != null)
		{
			hammer.SqueakerCollision(iCollision, rightSqueaker);
		}
	}
}
