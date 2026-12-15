using Godot;
using System;

[GlobalClass, Icon("res://addons/at-icons/node3d/film_camera.svg")]
public partial class TrainwreckedCamera : Camera3D
{
	[Export] public float ShakeDecay { get; set; } = 4.0f;
	[Export] public float MaxShakeOffset { get; set; } = 15.0f;

	private float _shake;

	public override void _Ready()
	{
	}

	public override void _Process(double delta)
	{
		if (_shake <= 0.0f)
		{
			HOffset = 0.0f;
			VOffset = 0.0f;
			return;
		}

		_shake = Mathf.Max(_shake - ShakeDecay * (float)delta, 0.0f);

		float magnitude = _shake * _shake * MaxShakeOffset;
		HOffset = (GD.Randf() * 2.0f - 1.0f) * magnitude;
		VOffset = (GD.Randf() * 2.0f - 1.0f) * magnitude;
	}

	/// <summary>
	/// Applies shake additively, manipulating h and v offsets (not actual transforms)
	/// </summary>
	/// <param name="amount"></param>
	public void ApplyShake(float amount)
	{
		_shake = Mathf.Min(_shake + Mathf.Abs(amount), 1.0f);
	}
}
