namespace WarSkylinesII.Strategic
{
	internal sealed class DiplomaticAssessment
	{
		internal int Score;

		internal string Terms;

		internal string Reasons;

		internal string WouldAccept;

		internal int Hours;

		internal int Verdict
		{
			get
			{
				if (Score < 60)
				{
					return (Score >= 35) ? 1 : 0;
				}
				return 2;
			}
		}

		internal string Willingness
		{
			get
			{
				if (Score < 90)
				{
					if (Score < 60)
					{
						if (Score < 35)
						{
							return "Opposed";
						}
						return "Limited terms only";
					}
					return "Receptive";
				}
				return "Strongly supportive";
			}
		}
	}
}
