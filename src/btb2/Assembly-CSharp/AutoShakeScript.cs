using UnityEngine;

public class AutoShakeScript : MonoBehaviour
{
	public double updateTime = 0.6;

	public float shake_x = 0.2f;

	public float shake_y = 0.2f;

	private double timestamp;

	private int bladeshifts;

	public bool shakeFlag = true;

	public bool useRandomRadialShake;

	public float radialShakeIntensity = 0.3f;

	private Vector3 startShakePosition = Vector3.zero;

	private void Start()
	{
		if (useRandomRadialShake)
		{
			startShakePosition = base.transform.position;
		}
		else
		{
			base.transform.Translate(shake_x / 2f, shake_y / 2f, 0f);
		}
	}

	private void Update()
	{
		if ((double)Time.fixedTime - timestamp > updateTime)
		{
			if (shakeFlag)
			{
				shakeObject();
			}
			timestamp = Time.fixedTime;
		}
	}

	public void stopShake()
	{
		shakeFlag = false;
		if (useRandomRadialShake)
		{
			base.transform.position = startShakePosition;
		}
	}

	public void shakeObject()
	{
		if (useRandomRadialShake)
		{
			Vector3 position = startShakePosition + Random.insideUnitSphere * radialShakeIntensity;
			position.z = base.transform.position.z;
			base.transform.position = position;
			return;
		}
		if (bladeshifts < 1)
		{
			base.transform.Translate(0f - shake_x, 0f - shake_y, 0f);
			bladeshifts++;
		}
		else
		{
			base.transform.Translate(shake_x, shake_y, 0f);
			bladeshifts++;
		}
		if (bladeshifts > 1)
		{
			bladeshifts = 0;
		}
	}
}
