using System.Reflection;
using Xunit.Sdk;

namespace Optivem.Testing;

/// <summary>
/// Creates test cases for one or more channels, optionally combined with inline data, class data, or member data.
/// 
/// Simple usage (generates one test per channel):
/// [Theory]
/// [ChannelData(ChannelType.UI, ChannelType.API)]
/// public void Test(Channel channel) { }
/// 
/// Combined with inline data (generates Cartesian product):
/// [Theory]
/// [ChannelData(ChannelType.UI, ChannelType.API)]
/// [ChannelInlineData("", "Country must not be empty")]
/// [ChannelInlineData("   ", "Country must not be empty")]
/// public void Test(Channel channel, string value, string message) { }
/// 
/// Combined with class data:
/// [Theory]
/// [ChannelData(ChannelType.UI, ChannelType.API)]
/// [ChannelClassData(typeof(EmptyArgumentsProvider))]
/// public void Test(Channel channel, string value) { }
/// 
/// Combined with member data:
/// [Theory]
/// [ChannelData(ChannelType.UI, ChannelType.API)]
/// [ChannelMemberData(nameof(GetTestData))]
/// public void Test(Channel channel, string value, string message) { }
/// 
/// Generates: 2 channels � N data rows = 2N test cases.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public class ChannelDataAttribute : DataAttribute
{
    private readonly string[] _channels;
    private string? _channelSkipReason;

    private static Type THEORY_ATTRIBUTE_TYPE = Type.GetType("Xunit.TheoryAttribute, xunit.core")!;
    private static Type FACT_ATTRIBUTE_TYPE = Type.GetType("Xunit.FactAttribute, xunit.core")!;
    private static readonly Type INLINE_DATA_ATTRIBUTE_TYPE = Type.GetType("Xunit.InlineDataAttribute, xunit.core")!;
    private static readonly Type CLASS_DATA_ATTRIBUTE_TYPE = Type.GetType("Xunit.ClassDataAttribute, xunit.core")!;
    private static readonly Type MEMBER_DATA_ATTRIBUTE_TYPE = Type.GetType("Xunit.MemberDataAttribute, xunit.core")!;

    /// <summary>
    /// Additional channels that only the first data row should run on.
    /// All other rows run only on the base channels.
    /// Example: [ChannelData(ChannelType.API, AlsoForFirstRow = ChannelType.UI)]
    /// </summary>
    public string[] AlsoForFirstRow { get; set; } = Array.Empty<string>();

    public ChannelDataAttribute(params string[] channels)
    {
        _channels = channels ?? throw new ArgumentNullException(nameof(channels));

        if (_channels.Length == 0)
            throw new ArgumentException("At least one channel must be specified", nameof(channels));
    }

    /// <summary>
    /// Set when the CHANNEL filter leaves no test case: xUnit then reports the test as skipped
    /// with this reason instead of running it on another channel or failing with "No data found".
    /// </summary>
    public override string? Skip
    {
        get => _channelSkipReason ?? base.Skip;
        set => base.Skip = value;
    }

    public override IEnumerable<object[]> GetData(MethodInfo testMethod)
    {
        // Check for correct Theory attribute usage
        ValidateTheoryAttributePresent(testMethod);
        
        // Check for incorrect usage of standard xUnit attributes
        ValidateNoStandardXUnitAttributes(testMethod);

        // Filter channels by CHANNEL env var when set (enables per-suite API vs UI separation in the test runner).
        // A filter that matches none of the channels leaves none: the test must not widen to the other channels.
        var channelsToUse = _channels;
        var channelEnv = Environment.GetEnvironmentVariable("CHANNEL");
        if (!string.IsNullOrEmpty(channelEnv))
        {
            channelsToUse = _channels.Where(c => string.Equals(c, channelEnv, StringComparison.OrdinalIgnoreCase)).ToArray();
        }

        var rows = GetRows(testMethod, channelsToUse, channelEnv).ToList();
        _channelSkipReason = null;
        if (rows.Count == 0 && !string.IsNullOrEmpty(channelEnv))
        {
            // xUnit fails a theory with no data, so yield one placeholder row and report it as skipped.
            _channelSkipReason = $"{channelEnv} channel was not specified";
            rows.Add(new object[] { new Channel(channelEnv) });
        }

        return rows;
    }

    private IEnumerable<object[]> GetRows(MethodInfo testMethod, string[] channelsToUse, string? channelEnv)
    {

        // Check for ChannelInlineData attributes
        var inlineDataAttributes = testMethod
            .GetCustomAttributes(typeof(ChannelInlineDataAttribute), false)
            .Cast<ChannelInlineDataAttribute>()
            .ToArray();

        // Check for ChannelClassData attribute
        var classDataAttribute = testMethod
            .GetCustomAttribute<ChannelClassDataAttribute>();

        // Check for ChannelMemberData attribute
        var memberDataAttribute = testMethod
            .GetCustomAttribute<ChannelMemberDataAttribute>();

        // If no inline data, class data, or member data, just return channels (simple mode)
        if (inlineDataAttributes.Length == 0 && classDataAttribute == null && memberDataAttribute == null)
        {
            foreach (var channel in channelsToUse)
            {
                yield return new object[] { new Channel(channel) };
            }
        }
        // If ChannelInlineData is present
        else if (inlineDataAttributes.Length > 0)
        {
            for (int i = 0; i < inlineDataAttributes.Length; i++)
            {
                var inlineDataAttr = inlineDataAttributes[i];
                // Effective channels = base channels + per-row Also + alsoFirstRow (first row only)
                var effectiveChannels = channelsToUse.ToList();
                if (inlineDataAttr.Also != null && inlineDataAttr.Also.Length > 0)
                {
                    foreach (var also in inlineDataAttr.Also)
                    {
                        if (!string.IsNullOrEmpty(channelEnv) && !string.Equals(also, channelEnv, StringComparison.OrdinalIgnoreCase))
                            continue;
                        if (!effectiveChannels.Any(c => string.Equals(c, also, StringComparison.OrdinalIgnoreCase)))
                        {
                            effectiveChannels.Add(also);
                        }
                    }
                }
                if (i == 0 && AlsoForFirstRow.Length > 0)
                {
                    foreach (var also in AlsoForFirstRow)
                    {
                        if (!string.IsNullOrEmpty(channelEnv) && !string.Equals(also, channelEnv, StringComparison.OrdinalIgnoreCase))
                            continue;
                        if (!effectiveChannels.Any(c => string.Equals(c, also, StringComparison.OrdinalIgnoreCase)))
                        {
                            effectiveChannels.Add(also);
                        }
                    }
                }

                foreach (var channel in effectiveChannels)
                {
                    var testCase = new List<object> { new Channel(channel) };
                    testCase.AddRange(inlineDataAttr.Data);
                    yield return testCase.ToArray();
                }
            }
        }
        // If ChannelClassData is present
        else if (classDataAttribute != null)
        {
            // Get data from the provider class
            var providerInstance = Activator.CreateInstance(classDataAttribute.ProviderType);
            if (providerInstance is not IEnumerable<object[]> dataProvider)
            {
                throw new InvalidOperationException(
                    $"Type {classDataAttribute.ProviderType.Name} must implement IEnumerable<object[]>");
            }

            var dataRows = dataProvider.ToList();
            foreach (var (dataRow, rowIndex) in dataRows.Select((r, i) => (r, i)))
            {
                var effectiveChannels = GetEffectiveChannels(channelsToUse, rowIndex);
                foreach (var channel in effectiveChannels)
                {
                    var testCase = new List<object> { new Channel(channel) };
                    testCase.AddRange(dataRow);
                    yield return testCase.ToArray();
                }
            }
        }
        // If ChannelMemberData is present
        else if (memberDataAttribute != null)
        {
            // Get data from the member
            var memberType = memberDataAttribute.MemberType ?? testMethod.DeclaringType;
            if (memberType == null)
            {
                throw new InvalidOperationException("Cannot determine the type containing the member.");
            }

            var member = memberType.GetMember(memberDataAttribute.MemberName,
                BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance |
                BindingFlags.FlattenHierarchy)
                .FirstOrDefault();

            if (member == null)
            {
                throw new InvalidOperationException(
                    $"Could not find member '{memberDataAttribute.MemberName}' on type '{memberType.Name}'");
            }

            object? memberValue = member switch
            {
                MethodInfo method => method.Invoke(null, null),
                PropertyInfo property => property.GetValue(null),
                FieldInfo field => field.GetValue(null),
                _ => throw new InvalidOperationException(
                    $"Member '{memberDataAttribute.MemberName}' must be a method, property, or field")
            };

            if (memberValue is not IEnumerable<object[]> dataProvider)
            {
                throw new InvalidOperationException(
                    $"Member '{memberDataAttribute.MemberName}' must return IEnumerable<object[]>");
            }

            var memberDataRows = dataProvider.ToList();
            foreach (var (dataRow, rowIndex) in memberDataRows.Select((r, i) => (r, i)))
            {
                var effectiveChannels = GetEffectiveChannels(channelsToUse, rowIndex);
                foreach (var channel in effectiveChannels)
                {
                    var testCase = new List<object> { new Channel(channel) };
                    testCase.AddRange(dataRow);
                    yield return testCase.ToArray();
                }
            }
        }
    }



    private List<string> GetEffectiveChannels(string[] baseChannels, int rowIndex)
    {
        var channelEnv = Environment.GetEnvironmentVariable("CHANNEL");
        var channels = baseChannels.ToList();
        if (rowIndex == 0 && AlsoForFirstRow.Length > 0)
        {
            foreach (var also in AlsoForFirstRow)
            {
                if (!string.IsNullOrEmpty(channelEnv) && !string.Equals(also, channelEnv, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!channels.Any(c => string.Equals(c, also, StringComparison.OrdinalIgnoreCase)))
                {
                    channels.Add(also);
                }
            }
        }
        return channels;
    }

    private static void ValidateTheoryAttributePresent(MethodInfo testMethod)
    {
        // Check for [Theory] attribute
        var theoryAttribute = testMethod.GetCustomAttribute(THEORY_ATTRIBUTE_TYPE);
        
        // Check for [Fact] attribute
        var factAttribute = testMethod.GetCustomAttribute(FACT_ATTRIBUTE_TYPE);
        
        if (theoryAttribute == null && factAttribute != null)
        {
            throw new InvalidOperationException(
                $"[ChannelData] requires [Theory], not [Fact]. " +
                $"Change [Fact] to [Theory]. " +
                $"Example: [Theory] [ChannelData(\"UI\", \"API\")] public void Test(Channel channel) {{ }}");
        }
        
        if (theoryAttribute == null && factAttribute == null)
        {
            throw new InvalidOperationException(
                $"[ChannelData] requires [Theory] attribute. " +
                $"Add [Theory] before [ChannelData]. " +
                $"Example: [Theory] [ChannelData(\"UI\", \"API\")] public void Test(Channel channel) {{ }}");
        }
    }



    private static void ValidateNoStandardXUnitAttributes(MethodInfo testMethod)
    {
        // Check for [InlineData]
        var inlineData = testMethod.GetCustomAttribute(INLINE_DATA_ATTRIBUTE_TYPE);
        if (inlineData != null)
        {
            throw new InvalidOperationException(
                $"Cannot use [InlineData] with [ChannelData]. " +
                $"Use [ChannelInlineData] instead. " +
                $"Example: [ChannelData(\"UI\", \"API\")] [ChannelInlineData(\"value1\", \"message1\")]");
        }

        // Check for [ClassData]
        var classData = testMethod.GetCustomAttribute(CLASS_DATA_ATTRIBUTE_TYPE);
        if (classData != null)
        {
            throw new InvalidOperationException(
                $"Cannot use [ClassData] with [ChannelData]. " +
                $"Use [ChannelClassData] instead. " +
                $"Example: [ChannelData(\"UI\", \"API\")] [ChannelClassData(typeof(YourDataProvider))]");
        }

        // Check for [MemberData]
        var memberData = testMethod.GetCustomAttribute(MEMBER_DATA_ATTRIBUTE_TYPE);
        if (memberData != null)
        {
            throw new InvalidOperationException(
                $"Cannot use [MemberData] with [ChannelData]. " +
                $"Use [ChannelMemberData] instead. " +
                $"Example: [ChannelData(\"UI\", \"API\")] [ChannelMemberData(nameof(YourMethod))]");
        }
    }
}
