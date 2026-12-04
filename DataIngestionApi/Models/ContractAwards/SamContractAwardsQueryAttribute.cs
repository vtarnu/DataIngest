using System;

namespace DataIngestionApi.Models;

[AttributeUsage(AttributeTargets.Property)]
internal sealed class SamContractAwardsQueryAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}
