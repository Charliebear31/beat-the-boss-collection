using UnityEngine;

public class HallwayKeyScript : StageObjectScript
{
	public float pylonMoveDuration;

	public AudioClip shakeSound;

	public AudioClip flyAwaySound;

	public HallwayLockerScript dragToObject { get; set; }

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void ApplyStageObjectAction(GameObject iTouchedStageObject)
	{
		if (!(iTouchedStageObject == null))
		{
			HallwayLockerScript component = iTouchedStageObject.GetComponent<HallwayLockerScript>();
			if (component != null && component == dragToObject)
			{
				component.Unlock();
				Object.Destroy(base.gameObject);
			}
		}
	}
}
