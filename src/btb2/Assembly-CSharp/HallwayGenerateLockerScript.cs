using UnityEngine;

public class HallwayGenerateLockerScript : StageObjectScript
{
	public GameObject stage;

	public GameObject lockerToGenerate;

	public bool generate = true;

	public bool generateNerd;

	public bool potentialKeyLocker;

	public bool potentialBellLocker;

	protected override void Start()
	{
		base.Start();
		canClick = false;
		if (!generate)
		{
			return;
		}
		GameObject gameObject = ((!(lockerToGenerate != null)) ? ((GameObject)Object.Instantiate(Resources.Load("Locker"))) : ((GameObject)Object.Instantiate(lockerToGenerate)));
		gameObject.transform.position = theTransform.position + gameObject.transform.localPosition;
		if ((bool)stage)
		{
			gameObject.transform.parent = stage.transform;
		}
		HallwayLockerScript component = gameObject.GetComponent<HallwayLockerScript>();
		if (component != null)
		{
			component.potentialKeyLocker = potentialKeyLocker;
			component.potentialBellLocker = potentialBellLocker;
			if (generateNerd)
			{
				component.SetInitialNerdLocker();
			}
		}
	}
}
