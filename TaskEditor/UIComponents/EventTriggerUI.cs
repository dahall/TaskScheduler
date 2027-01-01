using System;
using System.ComponentModel;
using System.IO;
using System.Windows.Forms;
using System.Xml;

namespace Microsoft.Win32.TaskScheduler.UIComponents;

internal partial class EventTriggerUI : UserControl, ITriggerHandler
{
	protected bool isV2 = true;
	protected bool onAssignment = false;
	protected EventTrigger trigger;

	public event PropertyChangedEventHandler TriggerChanged;

	public EventTriggerUI() => InitializeComponent();

	[Browsable(false), DefaultValue(null), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public virtual string TargetServer { get; set; }

	[Browsable(false), DefaultValue(null), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public virtual Trigger Trigger
	{
		get { trigger?.Subscription = onEventCustomText.Text; return trigger; }
		set
		{
			if (value is not EventTrigger)
				throw new ArgumentException("Trigger property value on EventTriggerUI must be an EventTrigger.");

			onAssignment = true;
			InitializeEventLogList();
			trigger = (EventTrigger)value;
			UpdateCustomText();
			eventBasicRadio.Checked = TrySetBasic();
		}
	}

	[DefaultValue(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public virtual bool IsV2
	{
		get => isV2; set => isV2 = value;
	}

	public virtual bool IsTriggerValid() => onEventCustomText.TextLength > 0;

	/// <summary>
	/// Raises the <see cref="E:System.Windows.Forms.Control.Enter" /> event.
	/// </summary>
	/// <param name="e">An <see cref="T:System.EventArgs" /> that contains the event data.</param>
	protected override void OnEnter(EventArgs e)
	{
		base.OnEnter(e);
		InitializeEventLogList();
	}

	protected virtual void OnTriggerChanged(PropertyChangedEventArgs e)
	{
		if (TriggerChanged != null)
		{
			PropertyChangedEventHandler ev = TriggerChanged;
			ev(this, e);
		}
	}

	private static string GetFormattedXmlString(string xml)
	{
		if (!string.IsNullOrEmpty(xml))
		{
			XmlDocument xmlDoc = new();
			xmlDoc.LoadXml(xml);
			using StringWriter writer = new();
			using XmlTextWriter xmlW = new(writer);
			xmlW.Formatting = Formatting.Indented;
			xmlDoc.WriteTo(xmlW);
			xmlW.Flush();
			return writer.ToString();
		}
		return null;
	}

	private void eventBasicRadio_CheckedChanged(object sender, EventArgs e)
	{
		bool basic = eventBasicRadio.Checked || !eventCustomRadio.Checked;
		onEventBasicPanel.Visible = basic;
		onEventCustomPanel.Visible = !basic;
	}

	private int? EventId
	{
		get => int.TryParse(onEventIdText.Text, out int rid) ? rid : null;

		set => onEventIdText.Text = value.HasValue ? value.Value.ToString() : null;
	}

	private void InitializeEventLogList() => onEventLogCombo.DataSource ??= SystemEventEnumerator.GetEventLogDisplayObjects(TargetServer);

	private void onEventCustomText_Leave(object sender, EventArgs e)
	{
		trigger.Subscription = onEventCustomText.TextLength > 0 ? onEventCustomText.Text : null;
		TrySetBasic();
		OnTriggerChanged(new PropertyChangedEventArgs(nameof(Trigger)));
	}

	private void onEventIdText_KeyPress(object sender, KeyPressEventArgs e) => e.Handled = !char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar);

	private void onEventIdText_TextChanged(object sender, EventArgs e)
	{
		if (!long.TryParse(onEventIdText.Text, out long a))
			onEventIdText.Clear();
	}

	private void onEventLogCombo_SelectedIndexChanged(object sender, EventArgs e)
	{
		onEventSourceCombo.Items.Clear();
		if (onEventLogCombo.SelectedIndex != -1)
			onEventSourceCombo.Items.AddRange([.. SystemEventEnumerator.GetEventProviders(TargetServer, (string)onEventLogCombo.SelectedValue)]);
		onEventSourceCombo.SelectedIndex = onEventSourceCombo.Items.Count > 0 ? 0 : -1;
		UpdateCustomText();
		OnTriggerChanged(new PropertyChangedEventArgs(nameof(Trigger)));
	}

	private void onEventTextBox_Leave(object sender, EventArgs e)
	{
		if (onEventLogCombo.Text.Length > 0)
		{
			if (trigger != null && !onAssignment)
				trigger.SetBasic((string)onEventLogCombo.SelectedValue, onEventSourceCombo.Text, EventId);
			UpdateCustomText();
			OnTriggerChanged(new PropertyChangedEventArgs(nameof(Trigger)));
		}
	}

	[DefaultValue(false)]
	bool ITriggerHandler.ShowStartBoundary
	{
		get => false;
		set { }
	}

	private bool TrySetBasic()
	{
		if (trigger == null)
			return true;

		bool basic = trigger.GetBasic(out string log, out string source, out int? id);

		string sub = trigger.Subscription;
		if (string.IsNullOrEmpty(sub))
			basic = true;
		if (basic)
		{
			if (log != null)
				onEventLogCombo.SelectedValue = log;
			else
				onEventLogCombo.SelectedIndex = -1;
			onEventSourceCombo.Text = source;
			EventId = id;
		}

		return basic;
	}

	private void UpdateCustomText()
	{
		string xml = trigger == null ? EventTrigger.BuildQuery((string)onEventLogCombo.SelectedValue,
			onEventSourceCombo.Text.Length == 0 ? null : onEventSourceCombo.Text, EventId) : trigger.Subscription;
		onEventCustomText.Text = GetFormattedXmlString(xml);
	}

	private void editBtn_Click(object sender, EventArgs e)
	{
		using EventActionFilterEditor dlg = new(onEventCustomText.Text) { StartPosition = FormStartPosition.CenterParent };
		if (dlg.ShowDialog(this) == DialogResult.OK)
		{
			onEventCustomText.Text = dlg.Subscription;
			eventBasicRadio.Enabled = TrySetBasic();
		}
	}
}
