namespace Autonomos.Core;

/// <summary>
/// Authority boundary attached to every event so the prompt builder keeps untrusted
/// external content isolated from owner instructions.
/// </summary>
public enum TrustRole
{
    Owner,
    External,
    System
}
