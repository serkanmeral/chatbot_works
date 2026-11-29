using CarbonIT.Helpdesk.Domain.Answering;

namespace CarbonIT.Helpdesk.Domain.Tests;

public sealed class TopicLabelTests
{
    [Theory]
    [InlineData(TopicLabel.Product)]
    [InlineData(TopicLabel.Measurement)]
    [InlineData(TopicLabel.Conditions)]
    [InlineData(TopicLabel.Rate)]
    [InlineData(TopicLabel.ApplicationSteps)]
    [InlineData(TopicLabel.OutOfScope)]
    [InlineData(TopicLabel.Other)]
    public void Closed_list_labels_are_accepted(string label)
    {
        Assert.Equal(label, TopicLabel.Create(label).Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("uydurma konu")]
    public void Labels_outside_the_list_are_rejected(string? label)
    {
        Assert.Throws<TopicLabelException>(() => TopicLabel.Create(label));
    }
}
