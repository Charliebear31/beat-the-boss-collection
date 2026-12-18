using UnityEngine;

public class PotatoChipsBossZitWeaponScript : MonoBehaviour
{
	public GameObject secondaryFlowPS;

	private void Start()
	{
	}

	private void Update()
	{
	}

	public void switchDirection(bool isleft)
	{
		if (isleft)
		{
			GetComponent<ParticleEmitter>().localVelocity = new Vector3(-2f, 1f, 0f);
			secondaryFlowPS.gameObject.GetComponent<ParticleEmitter>().localVelocity = new Vector3(-2f, 1f, 0f);
		}
		else
		{
			GetComponent<ParticleEmitter>().localVelocity = new Vector3(2f, 1f, 0f);
			secondaryFlowPS.gameObject.GetComponent<ParticleEmitter>().localVelocity = new Vector3(2f, 1f, 0f);
		}
	}
}
