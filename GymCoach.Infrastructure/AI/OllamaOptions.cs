using System;
using System.Collections.Generic;
using System.Text;

namespace GymCoach.Infrastructure.AI
{
	public sealed class OllamaOptions
	{
		public string Endpoint { get; set; } = "http://localhost:11434";
		public string Model { get; set; } = "qwen3:4b";
	}
}
