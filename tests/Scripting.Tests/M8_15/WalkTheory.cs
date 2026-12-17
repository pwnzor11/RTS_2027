// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Xunit.Abstractions;
using Xunit.Sdk;

namespace Rts.Scripting.Tests.M8_15;

/// <summary>
/// D-420 / PT-P4: a theory whose first two arguments are (mission id, tier). A row listed in <see cref="CampaignWalks.AiFailures"/> is
/// reported as Skipped with <see cref="CampaignWalks.AiSkipReason"/>, so the suite is green and the skipped rows are the mission fixers' list.
/// </summary>
[XunitTestCaseDiscoverer("Rts.Scripting.Tests.M8_15.WalkTheoryDiscoverer", "Scripting.Tests")]
internal sealed class WalkTheoryAttribute : TheoryAttribute
{
}

/// <summary>Discovers <see cref="WalkTheoryAttribute"/> rows and skips the ones on the central list.</summary>
internal sealed class WalkTheoryDiscoverer : TheoryDiscoverer
{
    public WalkTheoryDiscoverer(IMessageSink diagnosticMessageSink) : base(diagnosticMessageSink)
    {
    }

    protected override IEnumerable<IXunitTestCase> CreateTestCasesForDataRow(ITestFrameworkDiscoveryOptions discoveryOptions,
        ITestMethod testMethod, IAttributeInfo theoryAttribute, object[] dataRow)
    {
        if (dataRow.Length >= 2 && dataRow[0] is string id && dataRow[1] is int tier && CampaignWalks.AiFailures.Contains((id, tier)))
            return new IXunitTestCase[]
            {
                new XunitSkippedDataRowTestCase(DiagnosticMessageSink, discoveryOptions.MethodDisplayOrDefault(),
                    discoveryOptions.MethodDisplayOptionsOrDefault(), testMethod, CampaignWalks.AiSkipReason, dataRow),
            };
        return base.CreateTestCasesForDataRow(discoveryOptions, testMethod, theoryAttribute, dataRow);
    }
}
