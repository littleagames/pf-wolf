using PFWolf.Assets;
using PFWolf.Editor.Editing;
using PFWolf.Loaders;
using YamlDotNet.RepresentationModel;

namespace PFWolf.Tests;

/// <summary>
/// A menudefs component's params, as one mapping or a list of one-key mappings: the game reads
/// both the same, and the menu window saves each in the form it had
/// </summary>
public class MenuParamsFormTests
{
    private const string AsMapping = """
        components:
          - id: "window"
            type: "Window"
            params: { x: 68, y: 52, width: 178, height: 110 }
        """;

    private const string AsList = """
        components:
          - id: "window"
            type: "Window"
            params:
              - x: 68
              - y: 52
              - width: 178
              - height: 110
        """;

    [Test]
    public void One_Mapping_Is_Read_As_The_List_Is()
    {
        // Act
        var mapping = YamlDataEntryLoader.Deserialize<MenuAsset>(AsMapping).Components!.Single().Params;
        var list = YamlDataEntryLoader.Deserialize<MenuAsset>(AsList).Components!.Single().Params;

        // Assert: a key each, in order
        Assert.That(mapping.Select(p => p.Single()), Is.EqualTo(list.Select(p => p.Single())));
        Assert.That(mapping.Select(p => p.Single().Key), Is.EqualTo(new[] { "x", "y", "width", "height" }));
    }

    [TestCase(AsMapping, typeof(YamlMappingNode))]
    [TestCase(AsList, typeof(YamlSequenceNode))]
    public void The_Menu_Window_Saves_Params_In_The_Form_They_Had(string yaml, Type form)
    {
        // Arrange: the height changed in the fields
        var tree = YamlTree.Parse(yaml)!;
        var editable = MenuEditing.ToEditable(tree);
        var window = (YamlMappingNode)((YamlSequenceNode)editable.Children[new YamlScalarNode("components")])[0];
        ((YamlMappingNode)window.Children[new YamlScalarNode("params")]).Children[new YamlScalarNode("height")] = new YamlScalarNode("150");

        // Act
        var saved = MenuEditing.FromEditable(editable, tree);

        // Assert
        var savedWindow = (YamlMappingNode)((YamlSequenceNode)saved.Children[new YamlScalarNode("components")])[0];
        Assert.That(savedWindow.Children[new YamlScalarNode("params")], Is.TypeOf(form));
        var read = YamlDataEntryLoader.Deserialize<MenuAsset>(YamlTree.ToText(saved)).Components!.Single().Params;
        Assert.That(read.Single(p => p.ContainsKey("height"))["height"], Is.EqualTo("150"));
    }

    [TestCase(AsMapping, typeof(YamlMappingNode))]
    [TestCase(AsList, typeof(YamlSequenceNode))]
    public void A_New_Component_Takes_The_Form_Its_Menu_Uses(string yaml, Type form)
    {
        // Arrange: a Fill added in the fields
        var tree = YamlTree.Parse(yaml)!;
        var editable = MenuEditing.ToEditable(tree);
        ((YamlSequenceNode)editable.Children[new YamlScalarNode("components")]).Add(new YamlMappingNode
        {
            { "id", "fill" }, { "type", "Fill" }, { "params", new YamlMappingNode { { "x", "1" }, { "y", "2" } } },
        });

        // Act
        var saved = MenuEditing.FromEditable(editable, tree);

        // Assert
        var fill = (YamlMappingNode)((YamlSequenceNode)saved.Children[new YamlScalarNode("components")])[1];
        Assert.That(fill.Children[new YamlScalarNode("params")], Is.TypeOf(form));
    }
}
