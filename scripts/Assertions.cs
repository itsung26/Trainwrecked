using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

/// <summary>
/// Unit testing assertion helpers.
/// </summary>
public partial class Assertions
{
	public static void AssertEquals<T>(T expected, T actual, string message = null)
	{
		if (!EqualityComparer<T>.Default.Equals(expected, actual))
		{
			Fail(FormatMessage(message, $"expected: <{Format(expected)}> but was: <{Format(actual)}>"));
		}
	}

	public static void AssertNotEquals<T>(T unexpected, T actual, string message = null)
	{
		if (EqualityComparer<T>.Default.Equals(unexpected, actual))
		{
			Fail(FormatMessage(message, $"expected not equal to: <{Format(unexpected)}>"));
		}
	}

	public static void AssertTrue(bool condition, string message = null)
	{
		if (!condition)
		{
			Fail(FormatMessage(message, "expected: <true> but was: <false>"));
		}
	}

	public static void AssertFalse(bool condition, string message = null)
	{
		if (condition)
		{
			Fail(FormatMessage(message, "expected: <false> but was: <true>"));
		}
	}

	public static void AssertNull(object actual, string message = null)
	{
		if (actual is not null)
		{
			Fail(FormatMessage(message, $"expected: <null> but was: <{Format(actual)}>"));
		}
	}

	public static void AssertNotNull(object actual, string message = null)
	{
		if (actual is null)
		{
			Fail(FormatMessage(message, "expected: not <null>"));
		}
	}

	public static void AssertSame(object expected, object actual, string message = null)
	{
		if (!ReferenceEquals(expected, actual))
		{
			Fail(FormatMessage(message, $"expected same reference: <{Format(expected)}> but was: <{Format(actual)}>"));
		}
	}

	public static void AssertNotSame(object unexpected, object actual, string message = null)
	{
		if (ReferenceEquals(unexpected, actual))
		{
			Fail(FormatMessage(message, $"expected different reference than: <{Format(unexpected)}>"));
		}
	}

	public static void AssertArrayEquals<T>(T[] expected, T[] actual, string message = null)
	{
		if (ReferenceEquals(expected, actual))
		{
			return;
		}

		if (expected is null || actual is null)
		{
			Fail(FormatMessage(message, $"array mismatch: expected: <{Format(expected)}> but was: <{Format(actual)}>"));
		}

		if (expected.Length != actual.Length)
		{
			Fail(FormatMessage(message, $"array lengths differ, expected: <{expected.Length}> but was: <{actual.Length}>"));
		}

		for (int i = 0; i < expected.Length; i++)
		{
			if (!EqualityComparer<T>.Default.Equals(expected[i], actual[i]))
			{
				Fail(FormatMessage(message, $"arrays first differed at element [{i}]; expected: <{Format(expected[i])}> but was: <{Format(actual[i])}>"));
			}
		}
	}

	public static T AssertThrows<T>(Action executable, string message = null) where T : Exception
	{
		AssertNotNull(executable, "executable must not be null");

		try
		{
			executable();
		}
		catch (T exception)
		{
			return exception;
		}
		catch (Exception exception)
		{
			throw new AssertionFailedException(FormatMessage(message, $"unexpected exception type thrown: <{exception.GetType().Name}> expected: <{typeof(T).Name}>"));
		}

		throw new AssertionFailedException(FormatMessage(message, $"expected <{typeof(T).Name}> to be thrown, but nothing was thrown"));
	}

	public static void AssertDoesNotThrow(Action executable, string message = null)
	{
		AssertNotNull(executable, "executable must not be null");

		try
		{
			executable();
		}
		catch (Exception exception)
		{
			Fail(FormatMessage(message, $"unexpected exception thrown: <{exception.GetType().Name}>: {exception.Message}"));
		}
	}

	public static void AssertAll(params Action[] executables)
	{
		AssertNotNull(executables, "executables must not be null");

		var failures = new List<Exception>();
		foreach (Action executable in executables)
		{
			if (executable is null)
			{
				failures.Add(new AssertionFailedException("executable must not be null"));
				continue;
			}

			try
			{
				executable();
			}
			catch (Exception exception)
			{
				failures.Add(exception);
			}
		}

		if (failures.Count == 0)
		{
			return;
		}

		var builder = new StringBuilder();
		builder.AppendLine($"Multiple failures ({failures.Count}):");
		for (int i = 0; i < failures.Count; i++)
		{
			builder.AppendLine($"  {i + 1}. {failures[i].Message}");
		}

		Fail(builder.ToString().TrimEnd());
	}

	[DoesNotReturn]
	public static void Fail(string message = null)
	{
		throw new AssertionFailedException(string.IsNullOrEmpty(message) ? "assertion failed" : message);
	}

	static string FormatMessage(string message, string detail)
	{
		return string.IsNullOrEmpty(message) ? detail : $"{message} ==> {detail}";
	}

	static string Format(object value)
	{
		return value is null ? "null" : value.ToString();
	}
}

public class AssertionFailedException : Exception
{
	public AssertionFailedException(string message) : base(message)
	{
	}
}
