using Microsoft.Win32.TaskScheduler;
using System;

namespace TestTaskServiceConsole;

class Program
{
	static void Main(string[] args)
	{
		Console.WriteLine("Root folder tasks:");
		//using (var ts = new TaskService(null, forceV1: true))
		TaskService ts = TaskService.Instance;
		foreach (Task t in ts.RootFolder.EnumerateTasks())
			Console.WriteLine(t.Name);
	}
}