using System.Collections.Generic;
using System.Linq;

namespace System.Security.AccessControl;

/// <summary>Extensions for classes in the System.Security.AccessControl namespace.</summary>
public static class AccessControlExtension
{
	/// <summary>Canonicalizes the specified Access Control List.</summary>
	/// <param name="acl">The Access Control List.</param>
	public static void Canonicalize(this RawAcl acl)
	{
		if (acl == null) throw new ArgumentNullException(nameof(acl));

		// Extract aces to list
		List<GenericAce> aces = [with(acl.Cast<GenericAce>())];

		// Sort aces based on canonical order
		aces.Sort((a, b) => Comparer<byte>.Default.Compare(GetComparisonValue(a), GetComparisonValue(b)));

		// Add sorted aces back to ACL
		while (acl.Count > 0) acl.RemoveAce(0);
		int aceIndex = 0;
		aces.ForEach(ace => acl.InsertAce(aceIndex++, ace));
	}

	/// <summary>Sort ACEs according to canonical form for this <see cref="ObjectSecurity"/>.</summary>
	/// <param name="objectSecurity">The object security whose DiscretionaryAcl will be made canonical.</param>
	public static void CanonicalizeAccessRules(this ObjectSecurity objectSecurity)
	{
		if (objectSecurity == null) throw new ArgumentNullException(nameof(objectSecurity));
		if (objectSecurity.AreAccessRulesCanonical) return;

		// Get raw SD from objectSecurity and canonicalize DACL
		RawSecurityDescriptor sd = new(objectSecurity.GetSecurityDescriptorBinaryForm(), 0);
		sd.DiscretionaryAcl.Canonicalize();

		// Convert SD back into objectSecurity
		objectSecurity.SetSecurityDescriptorBinaryForm(sd.GetBinaryForm());
	}

	/// <summary>Returns an array of byte values that represents the information contained in this <see cref="GenericSecurityDescriptor"/> object.</summary>
	/// <param name="sd">The <see cref="GenericSecurityDescriptor"/> object.</param>
	/// <returns>The byte array into which the contents of the <see cref="GenericSecurityDescriptor"/> is marshaled.</returns>
	public static byte[] GetBinaryForm(this GenericSecurityDescriptor sd)
	{
		if (sd == null) throw new ArgumentNullException(nameof(sd));
		byte[] bin = new byte[sd.BinaryLength];
		sd.GetBinaryForm(bin, 0);
		return bin;
	}

	// A canonical ACL must have ACES sorted according to the following order:
	// 1. Access-denied on the object
	// 2. Access-denied on a child or property
	// 3. Access-allowed on the object
	// 4. Access-allowed on a child or property
	// 5. All inherited ACEs
	private static byte GetComparisonValue(GenericAce ace) => (ace.AceFlags & AceFlags.Inherited) != 0
			? (byte)5
			: (byte)(ace.AceType switch
			{
				AceType.AccessDenied or AceType.AccessDeniedCallback or AceType.SystemAudit or AceType.SystemAlarm or AceType.SystemAuditCallback or AceType.SystemAlarmCallback => 0,
				AceType.AccessDeniedObject or AceType.AccessDeniedCallbackObject or AceType.SystemAuditObject or AceType.SystemAlarmObject or AceType.SystemAuditCallbackObject or AceType.SystemAlarmCallbackObject => 1,
				AceType.AccessAllowed or AceType.AccessAllowedCallback => 2,
				AceType.AccessAllowedObject or AceType.AccessAllowedCallbackObject => 3,
				_ => 4,
			});
}