using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms.Design;

namespace Microsoft.Win32.TaskScheduler.Design;

internal class TaskPropertiesControlDesigner : ControlDesigner
{
	private static readonly string[] propsToRemove = [ "AutoScrollOffset", "AutoSize", "AutoSizeMode", "BackColor",
		"BackgroundImage", "BackgroundImageLayout", "ContextMenuStrip", "Cursor", "ForeColor", "UseWaitCursor", "Visible" ];

	private DesignerActionListCollection actionList;

	public override DesignerActionListCollection ActionLists
	{
		get
		{
			actionList ??= [with([new InternalActionList(this)])];
			return actionList;
		}
	}

	public override void Initialize(IComponent component)
	{
		base.Initialize(component);
		DesignerActionService service = GetService(typeof(DesignerActionService)) as DesignerActionService;
		service?.Remove(component);
	}

	protected override void PreFilterProperties(System.Collections.IDictionary properties)
	{
		base.PreFilterProperties(properties);
		foreach (string p in propsToRemove)
			if (properties.Contains(p))
				properties.Remove(p);
	}

	internal class InternalActionList : DesignerActionList
	{
		public InternalActionList(TaskPropertiesControlDesigner ctrlDesigner) : base(ctrlDesigner.Component) => base.AutoShow = true;

		public AvailableTaskTabs AvailableTabs
		{
			get => Control.AvailableTabs; set => SetProperty(nameof(AvailableTabs), value);
		}

		public bool Editable
		{
			get => Control.Editable; set => SetProperty(nameof(Editable), value);
		}

		public bool ShowErrors
		{
			get => Control.ShowErrors; set => SetProperty(nameof(ShowErrors), value);
		}

		private TaskPropertiesControl Control => Component as TaskPropertiesControl;

		public override DesignerActionItemCollection GetSortedActionItems()
		{
			DesignerActionItemCollection col =
			[
				new DesignerActionHeaderItem("Behavior"),
				new DesignerActionPropertyItem("AvailableTabs", "Displayed tabs:", "Behavior"),
				new DesignerActionPropertyItem("Editable", "Editable:", "Behavior"),
				new DesignerActionPropertyItem("ShowErrors", "Show errors:", "Behavior"),
			];
			return col;
		}

		private void SetProperty(string propertyName, object value)
		{
			PropertyDescriptor property = TypeDescriptor.GetProperties(Control)[propertyName];
			property?.SetValue(Control, value);
		}
	}
}