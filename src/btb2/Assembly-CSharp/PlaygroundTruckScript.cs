using System;
using UnityEngine;

public class PlaygroundTruckScript : StageObjectScript
{
	public AudioClip creationSound;

	public GameObject iceCreamSign;

	public GameObject iceCreamCone;

	private static Vector3 POS_ICE_CREAM_SIGN = new Vector3(0.14f, 0.29f, 0.001f);

	private static Vector3 POS_ICE_CREAM_CONE = new Vector3(0.13f, -0.04f, -0.06f);

	protected bool isTruckAtDestination;

	protected WaypointMovingScript waypointMovingScript;

	protected override void Awake()
	{
		base.Awake();
	}

	protected override void Start()
	{
		base.Start();
		waypointMovingScript = base.gameObject.GetComponent<WaypointMovingScript>();
		WaypointMovingScript obj = waypointMovingScript;
		obj.movingWaypointDoneDelegate = (WaypointMovingScript.MovingWaypointDoneDelegate)Delegate.Combine(obj.movingWaypointDoneDelegate, new WaypointMovingScript.MovingWaypointDoneDelegate(SetTruckAtDestination));
		isTruckAtDestination = false;
		iceCreamSign.transform.localPosition = GHConst.POS_OFF_SCREEN;
		iceCreamCone.transform.localPosition = GHConst.POS_OFF_SCREEN;
	}

	public void StartMovingTruck()
	{
		GHTool.PlaySound(creationSound, base.gameObject.transform.position);
		WaypointMovingScript component = base.gameObject.GetComponent<WaypointMovingScript>();
		if (component != null)
		{
			component.StartMoving();
		}
	}

	public void ShowIceCreamSign()
	{
		iceCreamSign.transform.localPosition = POS_ICE_CREAM_SIGN;
		iceCreamSign.GetComponent<PlaygroundIceCreamSignScript>().Animate();
		MonoBehaviour.print("showing ice cream SIGN");
	}

	public void ShowIceCreamCone()
	{
		iceCreamCone.transform.localPosition = POS_ICE_CREAM_CONE;
		iceCreamCone.GetComponent<PlaygroundIceCreamConeScript>().Animate();
		MonoBehaviour.print("showing ice cream cone");
		if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective11).objectiveState == ObjectiveState.Showing)
		{
			GameModel.instance.CompleteObjective(ObjectiveID.Objective11);
		}
	}

	protected void SetTruckAtDestination()
	{
		isTruckAtDestination = true;
		ShowIceCreamSign();
	}
}
