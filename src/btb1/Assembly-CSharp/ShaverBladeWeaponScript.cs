using UnityEngine;

public class ShaverBladeWeaponScript : MonoBehaviour
{
	public double updateTime = 0.6;

	public float shake_x = 0.2f;

	public float shake_y = 0.2f;

	private double timestamp;

	private int bladeshifts;

	public bool shakeFlag = true;

	private void Start()
	{
		base.transform.Translate(shake_x / 2f, shake_y / 2f, 0f);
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

	public void shakeObject()
	{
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
