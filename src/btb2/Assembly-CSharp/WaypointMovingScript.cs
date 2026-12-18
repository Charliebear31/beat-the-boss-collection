using System.Collections;
using UnityEngine;

public class WaypointMovingScript : MonoBehaviour
{
	public delegate void MovingWaypointDoneDelegate();

	public Transform[] waypoints;

	public float moveSpeed;

	protected int currentWaypoint;

	protected Transform theTransform;

	public MovingWaypointDoneDelegate movingWaypointDoneDelegate;

	private void Start()
	{
		theTransform = base.gameObject.transform;
		currentWaypoint = 0;
		theTransform.position = GetWayPoint(currentWaypoint);
		currentWaypoint = 1;
	}

	public void StartMoving()
	{
		StartCoroutine(WaitAndMoveToWaypoint());
	}

	protected IEnumerator WaitAndMoveToWaypoint()
	{
		for (int i = currentWaypoint; i < waypoints.Length; i++)
		{
			float currentDur = (waypoints[i].transform.localPosition - theTransform.localPosition).magnitude / moveSpeed;
			GHTool.StopAnimation(base.gameObject);
			GHTool.MoveTo(base.gameObject, waypoints[i].transform.localPosition, currentDur);
			GHTool.RotateTo(base.gameObject, waypoints[i].transform.rotation.eulerAngles, currentDur);
			yield return new WaitForSeconds(currentDur - 0.2f);
		}
		movingWaypointDoneDelegate();
	}

	protected Vector3 GetWayPoint(int iWaypointIndex)
	{
		if (iWaypointIndex < waypoints.Length)
		{
			return waypoints[iWaypointIndex].transform.position;
		}
		Debug.LogError("Waypoint Index is out of bound!");
		return Vector3.zero;
	}
}
