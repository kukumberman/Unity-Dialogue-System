using System;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using Yarn;
using Yarn.Compiler;
using Newtonsoft.Json;
using UnityEngine;

public sealed class YarnParser
{
    private readonly string _sourceText;

    private CompilationResult _compilationResult;

    public YarnParser(string sourceText)
    {
        _sourceText = sourceText;
    }

    public void Compile()
    {
        var compilationJob = CompilationJob.CreateFromString("fileName!", _sourceText);
        _compilationResult = Compiler.Compile(compilationJob);
    }

    public List<Node> GetNodes()
    {
        return _compilationResult.Program.Nodes.Values.ToList();
    }

    private string GetString(string lineId)
    {
        return _compilationResult.StringTable[lineId].text;
    }

    public DialogueStorage GetCustomData(Node yarnNode)
    {
        Debug.Assert(yarnNode.Instructions.Count == 2);
        Debug.Assert(yarnNode.Instructions[0].Opcode == Instruction.Types.OpCode.RunLine);
        Debug.Assert(yarnNode.Instructions[1].Opcode == Instruction.Types.OpCode.Stop);

        var lineIdWithCustomData = yarnNode.Instructions[0].Operands[0].StringValue;
        var customDataTextValueBase64 = GetString(lineIdWithCustomData);
        var customDataTextValueJson = Encoding.UTF8.GetString(
            Convert.FromBase64String(customDataTextValueBase64)
        );

        var data = JsonConvert.DeserializeObject<DialogueStorage>(customDataTextValueJson);

        return data;
    }

    public RuntimeNode ParseYarnNode(Node yarnNode)
    {
        var runtimeNode = new RuntimeNode
        {
            Id = yarnNode.Name,
            Tags = new List<string>(),
            BodyElements = new List<NodeBodyElement>(),
            Choices = new List<RuntimeChoice>(),
        };

        for (int j = 0; j < yarnNode.Tags.Count; j++)
        {
            var tag = yarnNode.Tags[j].Replace("#", "");
            runtimeNode.Tags.Add(tag);
        }

        int tempIndex = 0;

        for (int j = 0; j < yarnNode.Instructions.Count; j++)
        {
            var instruction = yarnNode.Instructions[j];

            if (instruction.Opcode == Instruction.Types.OpCode.RunLine)
            {
                AssertVerifyInstruction(instruction);

                var lineId = instruction.Operands[0].StringValue;
                var textValue = GetString(lineId);

                // xml elements are not processed on this stage
                runtimeNode.BodyElements.Add(new TextElement() { Value = textValue });
            }
            else if (instruction.Opcode == Instruction.Types.OpCode.AddOption)
            {
                AssertVerifyInstruction(instruction);

                var lineId = instruction.Operands[0].StringValue;
                var textValue = GetString(lineId);
                runtimeNode.Choices.Add(new RuntimeChoice() { Text = textValue, Next = null });
            }
            else if (instruction.Opcode == Instruction.Types.OpCode.PushString)
            {
                AssertVerifyInstruction(instruction);

                var nextNodeId = instruction.Operands[0].StringValue;
                var lastChoice = runtimeNode.Choices[tempIndex];
                lastChoice.Next = nextNodeId;
                tempIndex++;
            }
        }

        return runtimeNode;
    }

    public void ParseNodePlainText(RuntimeNode runtimeNode, DialogueNodeParser parser)
    {
        for (int i = 0; i < runtimeNode.BodyElements.Count; i++)
        {
            if (runtimeNode.BodyElements[i] is not TextElement textElement)
            {
                continue;
            }

            var textValue = textElement.Value;

            if (textValue.StartsWith("<") && textValue.EndsWith(">"))
            {
                if (parser.ParseHtmlBodyElement(textValue, out var element))
                {
                    runtimeNode.BodyElements[i] = element;
                }
            }
        }
    }

    public string GetNodeRawText(RuntimeNode runtimeNode)
    {
        var sb = new StringBuilder();

        for (int i = 0; i < runtimeNode.BodyElements.Count; i++)
        {
            if (runtimeNode.BodyElements[i] is not TextElement textElement)
            {
                continue;
            }

            var textValue = textElement.Value;
            sb.AppendLine(textValue);
        }

        return sb.ToString();
    }

    private static void AssertVerifyInstruction(Instruction instruction)
    {
        Debug.Assert(instruction.Operands[0].ValueCase == Operand.ValueOneofCase.StringValue);
    }
}
