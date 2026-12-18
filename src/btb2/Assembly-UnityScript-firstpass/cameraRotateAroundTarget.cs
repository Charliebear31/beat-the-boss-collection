using System;
using UnityEngine;

[Serializable]
[AddComponentMenu("Camera-Control/Mouse Orbit")]
public class cameraRotateAroundTarget : MonoBehaviour
{
	public Transform target;

	public float distance;

	public float xSpeed;

	public float ySpeed;

	public int yMinLimit;

	public int yMaxLimit;

	public int zoomRate;

	public float yOffset;

	private float x;

	private float y;

	public cameraRotateAroundTarget()
	{
		distance = 10f;
		xSpeed = 250f;
		ySpeed = 120f;
		yMinLimit = -20;
		yMaxLimit = 80;
		zoomRate = 25;
	}

	public virtual void Start()
	{
		Transform transform = GameObject.Find("Camera Target").transform;
		if ((bool)transform)
		{
			target = transform;
		}
		Vector3 eulerAngles = this.transform.eulerAngles;
		x = eulerAngles.y;
		y = eulerAngles.x;
	}

	public virtual void Update()
	{
		if (!Input.GetMouseButton(0) && (bool)target)
		{
			x += Input.GetAxis("Mouse X") * xSpeed * Time.deltaTime;
			y -= Input.GetAxis("Mouse Y") * ySpeed * Time.deltaTime;
			distance += (0f - Input.GetAxis("Mouse ScrollWheel") * Time.deltaTime) * (float)zoomRate * Mathf.Abs(distance);
			y = ClampAngle(y, yMinLimit, yMaxLimit);
			Quaternion quaternion = Quaternion.Euler(y, x, 0f);
			Vector3 vector = new Vector3(target.position.x, target.position.y + yOffset, target.position.z);
			Vector3 position = quaternion * new Vector3(0f, 0f, 0f - distance) + vector;
			transform.rotation = quaternion;
			transform.position = position;
		}
	}

	public static float ClampAngle(float angle, float min, float max)
	{
		if (!(angle >= -360f))
		{
			angle += 360f;
		}
		if (!(angle <= 360f))
		{
			angle -= 360f;
		}
		return Mathf.Clamp(angle, min, max);
	}

	public virtual void Main()
	{
	}
}
