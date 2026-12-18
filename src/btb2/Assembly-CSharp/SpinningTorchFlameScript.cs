using UnityEngine;

public class SpinningTorchFlameScript : MonoBehaviour
{
	public delegate void FlameTriggerDelegate(Collider iCollider);

	public FlameTriggerDelegate flameTriggerDelegate;

	private void Start()
	{
	}

	private void Update()
	{
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		if (flameTriggerDelegate != null)
		{
			flameTriggerDelegate(iCollider);
		}
	}
}
