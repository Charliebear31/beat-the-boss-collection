using UnityEngine;

public class MessageCreateCoins : Message
{
	public float coinAmount;

	public Vector3 position;

	public Transform fromTransform;

	public bool isDiamond;

	public MessageCreateCoins(float _coinAmount, Transform _transform)
	{
		new MessageCreateCoins(_coinAmount, new Vector3(0f, 0f, -0.54f), _transform);
	}

	public MessageCreateCoins(float _coinAmount)
	{
		new MessageCreateCoins(_coinAmount, new Vector3(0f, 0f, -0.54f), null);
	}

	public MessageCreateCoins(float _coinAmount, Vector3 _position)
	{
		new MessageCreateCoins(_coinAmount, _position, null);
	}

	public MessageCreateCoins(float _coinAmount, Vector3 _position, Transform _transform)
	{
		coinAmount = _coinAmount;
		position = _position;
		fromTransform = _transform;
		register("MSG_CREATE_COINS");
	}
}
