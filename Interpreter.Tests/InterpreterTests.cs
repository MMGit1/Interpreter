using System.Text.Json;
using Interpreter.Context;
using Interpreter.Exceptions;
using Interpreter.Parser.BinaryOperations;
using Interpreter.Parser.Expressions;
using Interpreter.Parser.Patterns;
using Interpreter.Parser.Results;
using Interpreter.Parser.Statements;

namespace Interpreter.Tests;

public class InterpreterTests
{
    [Fact]
    public void AssignmentAndWriteOutputsValue()
    {
        const string json = """
                            {
                              "seq": {
                                "left": {
                                  "assn": {
                                    "dst": "x",
                                    "src": {
                                      "const": 5
                                    }
                                  }
                                },
                                "right": {
                                  "write": {
                                    "var": "x"
                                  }
                                }
                              }
                            }
                            """;

        var output = Execute(json);

        Assert.Equal($"5{Environment.NewLine}", output);
    }

    [Fact]
    public void ArithmeticExpressionOutputs14()
    {
        const string json = """
                            {
                              "write": {
                                "binop": "+",
                                "left": {
                                  "const": 2
                                },
                                "right": {
                                  "binop": "*",
                                  "left": {
                                    "const": 3
                                  },
                                  "right": {
                                    "const": 4
                                  }
                                }
                              }
                            }
                            """;

        var output = Execute(json);

        Assert.Equal($"14{Environment.NewLine}", output);
    }

    [Fact]
    public void ReadAndWriteOutputsInput()
    {
        const string json = """
                            {
                              "seq": {
                                "left": {
                                  "read": "x"
                                },
                                "right": {
                                  "write": {
                                    "var": "x"
                                  }
                                }
                              }
                            }
                            """;

        var output = Execute(json, "42");

        Assert.Equal($"42{Environment.NewLine}", output);
    }

    [Fact]
    public void IfTrueExecutesThenBranch()
    {
        const string json = """
                            {
                              "if": {
                                "cond": {
                                  "const": 1
                                },
                                "then": {
                                  "write": {
                                    "const": 10
                                  }
                                },
                                "else": {
                                  "write": {
                                    "const": 20
                                  }
                                }
                              }
                            }
                            """;

        var output = Execute(json);

        Assert.Equal($"10{Environment.NewLine}", output);
    }

    [Fact]
    public void IfFalseExecutesElseBranch()
    {
        const string json = """
                            {
                              "if": {
                                "cond": {
                                  "const": 0
                                },
                                "then": {
                                  "write": {
                                    "const": 10
                                  }
                                },
                                "else": {
                                  "write": {
                                    "const": 20
                                  }
                                }
                              }
                            }
                            """;

        var output = Execute(json);

        Assert.Equal($"20{Environment.NewLine}", output);
    }

    [Fact]
    public void WhileExecutesUntilConditionBecomesFalse()
    {
        const string json = """
                            {
                              "seq": {
                                "left": {
                                  "assn": {
                                    "dst": "x",
                                    "src": {
                                      "const": 0
                                    }
                                  }
                                },
                                "right": {
                                  "while": {
                                    "cond": {
                                      "binop": "<",
                                      "left": {
                                        "var": "x"
                                      },
                                      "right": {
                                        "const": 3
                                      }
                                    },
                                    "body": {
                                      "seq": {
                                        "left": {
                                          "write": {
                                            "var": "x"
                                          }
                                        },
                                        "right": {
                                          "assn": {
                                            "dst": "x",
                                            "src": {
                                              "binop": "+",
                                              "left": {
                                                "var": "x"
                                              },
                                              "right": {
                                                "const": 1
                                              }
                                            }
                                          }
                                        }
                                      }
                                    }
                                  }
                                }
                              }
                            }
                            """;

        var output = Execute(json);

        var expected =
            $"0{Environment.NewLine}" +
            $"1{Environment.NewLine}" +
            $"2{Environment.NewLine}";

        Assert.Equal(expected, output);
    }

    [Fact]
    public void DoWhileExecutesBodyAtLeastOnce()
    {
        const string json = """
                            {
                              "do": {
                                "body": {
                                  "write": {
                                    "const": 7
                                  }
                                },
                                "cond": {
                                  "const": 0
                                }
                              }
                            }
                            """;

        var output = Execute(json);

        Assert.Equal($"7{Environment.NewLine}", output);
    }

    [Fact]
    public void SkipProducesNoOutput()
    {
        const string json = """
                            "skip"
                            """;

        var output = Execute(json);

        Assert.Equal(string.Empty, output);
    }

    [Theory]
    [InlineData("<", 2, 3, 1)]
    [InlineData("<", 3, 2, 0)]
    [InlineData("<=", 2, 2, 1)]
    [InlineData(">", 3, 2, 1)]
    [InlineData(">=", 2, 3, 0)]
    [InlineData("==", 5, 5, 1)]
    [InlineData("==", 5, 6, 0)]
    [InlineData("!=", 5, 6, 1)]
    public void ComparisonOperatorsReturnZeroOrOne(
        string operation,
        int left,
        int right,
        int expected)
    {
        var json = $$"""
                     {
                       "write": {
                         "binop": "{{operation}}",
                         "left": {
                           "const": {{left}}
                         },
                         "right": {
                           "const": {{right}}
                         }
                       }
                     }
                     """;

        var output = Execute(json);

        Assert.Equal(
            $"{expected}{Environment.NewLine}",
            output
        );
    }

    [Theory]
    [InlineData("&&", 1, 2, 1)]
    [InlineData("&&", 1, 0, 0)]
    [InlineData("!!", 0, 5, 1)]
    [InlineData("!!", 0, 0, 0)]
    public void LogicalOperatorsUseIntegerTruthiness(
        string operation,
        int left,
        int right,
        int expected)
    {
        var json = $$"""
                     {
                       "write": {
                         "binop": "{{operation}}",
                         "left": {
                           "const": {{left}}
                         },
                         "right": {
                           "const": {{right}}
                         }
                       }
                     }
                     """;

        var output = Execute(json);

        Assert.Equal(
            $"{expected}{Environment.NewLine}",
            output
        );
    }

    [Fact]
    public void UndefinedVariableThrowsException()
    {
        const string json = """
                            {
                              "write": {
                                "var": "x"
                              }
                            }
                            """;

        Assert.Throws<UndefinedVariableException>(
            () => Execute(json)
        );
    }

    [Fact]
    public void DivisionByZeroThrowsException()
    {
        const string json = """
                            {
                              "write": {
                                "binop": "/",
                                "left": {
                                  "const": 10
                                },
                                "right": {
                                  "const": 0
                                }
                              }
                            }
                            """;

        Assert.Throws<DivisionByZeroException>(
            () => Execute(json)
        );
    }

    [Fact]
    public void ModuloByZeroThrowsException()
    {
        const string json = """
                            {
                              "write": {
                                "binop": "%",
                                "left": {
                                  "const": 10
                                },
                                "right": {
                                  "const": 0
                                }
                              }
                            }
                            """;

        Assert.Throws<DivisionByZeroException>(
            () => Execute(json)
        );
    }

    [Fact]
    public void ReadWithoutInputThrowsException()
    {
        const string json = """
                            {
                              "read": "x"
                            }
                            """;

        Assert.Throws<NoInputException>(
            () => Execute(json)
        );
    }

    [Fact]
    public void AndDoesNotShortCircuit()
    {
        const string json = """
                            {
                              "write": {
                                "binop": "&&",
                                "left": {
                                  "const": 0
                                },
                                "right": {
                                  "binop": "/",
                                  "left": {
                                    "const": 1
                                  },
                                  "right": {
                                    "const": 0
                                  }
                                }
                              }
                            }
                            """;

        Assert.Throws<DivisionByZeroException>(
            () => Execute(json)
        );
    }

    [Fact]
    public void OrDoesNotShortCircuit()
    {
        const string json = """
                            {
                              "write": {
                                "binop": "!!",
                                "left": {
                                  "const": 1
                                },
                                "right": {
                                  "binop": "/",
                                  "left": {
                                    "const": 1
                                  },
                                  "right": {
                                    "const": 0
                                  }
                                }
                              }
                            }
                            """;

        Assert.Throws<DivisionByZeroException>(
            () => Execute(json)
        );
    }

    [Fact]
    public void StringValueCanBeWritten()
    {
        // Arrange
        const string json = """
                            {
                              "write": { "string": "hello" }
                            }
                            """;

        // Act
        var output = Execute(json);

        // Assert
        Assert.Equal($"hello{Environment.NewLine}", output);
    }

    [Fact]
    public void EqualReturnsOneForEqualStrings()
    {
        // Arrange
        const string json = """
                            {
                              "write": {
                                "binop": "==",
                                "left": { "string": "hello" },
                                "right": { "string": "hello" }
                              }
                            }
                            """;

        // Act
        var output = Execute(json);

        // Assert
        Assert.Equal($"1{Environment.NewLine}", output);
    }

    [Fact]
    public void CharacterSExpressionAndConsCanBeWritten()
    {
        // Arrange
        const string json = """
                            {
                              "seq": {
                                "left": {
                                  "write": {
                                    "binop": ":",
                                    "left": { "char": "x" },
                                    "right": {
                                      "array": [{ "const": 1 }, { "const": 2 }]
                                    }
                                  }
                                },
                                "right": {
                                  "write": {
                                    "sexp": {
                                      "name": "Node",
                                      "arguments": [
                                        { "const": 1 },
                                        { "string": "value" }
                                      ]
                                    }
                                  }
                                }
                              }
                            }
                            """;

        // Act
        var output = Execute(json);

        // Assert
        Assert.Equal(
            $"[x; 1; 2]{Environment.NewLine}Node(1, value){Environment.NewLine}",
            output
        );
    }

    [Fact]
    public void NestedArrayElementCanBeRead()
    {
        // Arrange
        const string json = """
                            {
                              "seq": {
                                "left": {
                                  "assn": {
                                    "dst": "array",
                                    "src": {
                                      "array": [
                                        { "const": 1 },
                                        { "array": [{ "const": 2 }] }
                                      ]
                                    }
                                  }
                                },
                                "right": {
                                  "write": {
                                    "index": {
                                      "array": {
                                        "index": {
                                          "array": { "var": "array" },
                                          "index": { "const": 1 }
                                        }
                                      },
                                      "index": { "const": 0 }
                                    }
                                  }
                                }
                              }
                            }
                            """;

        // Act
        var output = Execute(json);

        // Assert
        Assert.Equal($"2{Environment.NewLine}", output);
    }

    [Fact]
    public void ArrayElementCanBeAssigned()
    {
        // Arrange
        const string json = """
                            {
                              "seq": {
                                "left": {
                                  "assn": {
                                    "dst": "array",
                                    "src": {
                                      "array": [{ "const": 1 }, { "const": 2 }]
                                    }
                                  }
                                },
                                "right": {
                                  "seq": {
                                    "left": {
                                      "assn": {
                                        "dst": {
                                          "index": {
                                            "array": { "var": "array" },
                                            "index": { "const": 1 }
                                          }
                                        },
                                        "src": { "const": 42 }
                                      }
                                    },
                                    "right": {
                                      "write": {
                                        "index": {
                                          "array": { "var": "array" },
                                          "index": { "const": 1 }
                                        }
                                      }
                                    }
                                  }
                                }
                              }
                            }
                            """;

        // Act
        var output = Execute(json);

        // Assert
        Assert.Equal($"42{Environment.NewLine}", output);
    }

    [Fact]
    public void ArrayLengthWritesElementCount()
    {
        // Arrange
        const string json = """
                            {
                              "write": {
                                "length": {
                                  "array": [
                                    { "const": 1 },
                                    { "const": 2 },
                                    { "const": 3 }
                                  ]
                                }
                              }
                            }
                            """;

        // Act
        var output = Execute(json);

        // Assert
        Assert.Equal($"3{Environment.NewLine}", output);
    }

    [Fact]
    public void ArrayIsWrittenInSourceLanguageFormat()
    {
        // Arrange
        const string json = """
                            {
                              "write": {
                                "array": [{ "const": 1 }, { "const": 2 }]
                              }
                            }
                            """;

        // Act
        var output = Execute(json);

        // Assert
        Assert.Equal($"[1; 2]{Environment.NewLine}", output);
    }

    [Fact]
    public void NestedArraySumProgramOutputs21()
    {
        // Arrange
        var programPath = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "../../../../Interpreter/program.json"
            )
        );

        var json = File.ReadAllText(programPath);

        // Act
        var output = Execute(json);

        // Assert
        Assert.Equal($"21{Environment.NewLine}", output);
    }

    [Theory]
    [InlineData("hello", 5)]
    [InlineData("", 0)]
    public void StringLengthWritesCharacterCount(string value, int expected)
    {
        var json = $$"""
                     {
                       "write": {
                         "length": { "string": "{{value}}" }
                       }
                     }
                     """;

        var output = Execute(json);

        Assert.Equal($"{expected}{Environment.NewLine}", output);
    }

    [Theory]
    [InlineData(0, "h")]
    [InlineData(4, "o")]
    public void StringElementCanBeRead(int index, string expected)
    {
        var json = $$"""
                     {
                       "write": {
                         "index": {
                           "array": { "string": "hello" },
                           "index": { "const": {{index}} }
                         }
                       }
                     }
                     """;

        var output = Execute(json);

        Assert.Equal($"{expected}{Environment.NewLine}", output);
    }

    [Theory]
    [InlineData("ab", "cd", "abcd")]
    [InlineData("", "ab", "ab")]
    public void StringsCanBeConcatenated(string left, string right, string expected)
    {
        var json = $$"""
                     {
                       "write": {
                         "binop": "+",
                         "left": { "string": "{{left}}" },
                         "right": { "string": "{{right}}" }
                       }
                     }
                     """;

        var output = Execute(json);

        Assert.Equal($"{expected}{Environment.NewLine}", output);
    }

    [Fact]
    public void ArraysCanBeConcatenated()
    {
        const string json = """
                            {
                              "write": {
                                "binop": "+",
                                "left": { "array": [{ "const": 1 }, { "const": 2 }] },
                                "right": { "array": [{ "const": 3 }] }
                              }
                            }
                            """;

        var output = Execute(json);

        Assert.Equal($"[1; 2; 3]{Environment.NewLine}", output);
    }

    [Theory]
    [InlineData("<", "abc", "abd", 1)]
    [InlineData("<", "abd", "abc", 0)]
    [InlineData("<", "ab", "abc", 1)]
    [InlineData("<=", "abc", "abc", 1)]
    [InlineData("<=", "abd", "abc", 0)]
    [InlineData(">", "abd", "abc", 1)]
    [InlineData(">", "abc", "abc", 0)]
    [InlineData(">=", "abc", "abc", 1)]
    [InlineData(">=", "abc", "abd", 0)]
    public void StringComparisonOperatorsReturnZeroOrOne(
        string operation,
        string left,
        string right,
        int expected)
    {
        var json = $$"""
                     {
                       "write": {
                         "binop": "{{operation}}",
                         "left": { "string": "{{left}}" },
                         "right": { "string": "{{right}}" }
                       }
                     }
                     """;

        var output = Execute(json);

        Assert.Equal($"{expected}{Environment.NewLine}", output);
    }

    [Theory]
    [InlineData("<")]
    [InlineData("-")]
    public void UnsupportedIntegerAndStringOperationsThrowException(string operation)
    {
        var json = $$"""
                     {
                       "write": {
                         "binop": "{{operation}}",
                         "left": { "const": 1 },
                         "right": { "string": "hello" }
                       }
                     }
                     """;

        Assert.Throws<InvalidValueTypeException>(
            () => Execute(json)
        );
    }

    [Theory]
    [InlineData("-42", "-42")]
    [InlineData("\"hello world\"", "hello world")]
    [InlineData("'x'", "x")]
    [InlineData("[]", "[]")]
    [InlineData("[1, [2, 3], \"x\"]", "[1; [2; 3]; x]")]
    [InlineData("Node(1, Nil)", "Node(1, Nil)")]
    public void ReadSupportsComplexValues(string input, string expected)
    {
        const string json = """
                            {
                              "seq": {
                                "left": { "read": "x" },
                                "right": { "write": { "var": "x" } }
                              }
                            }
                            """;

        var output = Execute(json, input);

        Assert.Equal($"{expected}{Environment.NewLine}", output);
    }

    [Theory]
    [InlineData("\"abc\"", "axc", "3")]
    [InlineData("Node(1, 2)", "Node(1, x)", "2")]
    public void IndexedValuesCanBeChanged(string input, string expected, string length)
    {
        const string json = """
                            {
                              "seq": {
                                "left": { "read": "value" },
                                "right": {
                                  "seq": {
                                    "left": {
                                      "set": {
                                        "context": { "var": "value" },
                                        "index": { "const": 1 },
                                        "value": { "char": "x" }
                                      }
                                    },
                                    "right": {
                                      "seq": {
                                        "left": { "write": { "var": "value" } },
                                        "right": {
                                          "seq": {
                                            "left": {
                                              "write": {
                                                "index": {
                                                  "array": { "var": "value" },
                                                  "index": { "const": 1 }
                                                }
                                              }
                                            },
                                            "right": {
                                              "write": { "length": { "var": "value" } }
                                            }
                                          }
                                        }
                                      }
                                    }
                                  }
                                }
                              }
                            }
                            """;

        var output = Execute(json, input);

        Assert.Equal(
            $"{expected}{Environment.NewLine}x{Environment.NewLine}{length}{Environment.NewLine}",
            output
        );
    }

    [Fact]
    public void ReadPreservesValuesOnSameLine()
    {
        const string json = """
                            {
                              "seq": {
                                "left": { "read": "x" },
                                "right": {
                                  "seq": {
                                    "left": { "read": "y" },
                                    "right": {
                                      "write": {
                                        "binop": "+",
                                        "left": { "var": "x" },
                                        "right": { "var": "y" }
                                      }
                                    }
                                  }
                                }
                              }
                            }
                            """;

        var output = Execute(json, "2 3");

        Assert.Equal($"5{Environment.NewLine}", output);
    }

    [Theory]
    [InlineData("[1, 2")]
    [InlineData("\"unclosed")]
    [InlineData("Node(1,)")]
    public void ReadRejectsInvalidInput(string input)
    {
        const string json = """
                            { "read": "x" }
                            """;

        Assert.Throws<FormatException>(() => Execute(json, input));
    }

    [Theory]
    [InlineData("7", "#int", "1")]
    [InlineData("\"abc\"", "#string", "1")]
    [InlineData("[1, 2]", "#array", "1")]
    [InlineData("Node(1)", "#sexp", "1")]
    [InlineData("7", "#string", "0")]
    [InlineData("\"abc\"", "#array", "0")]
    public void SwitchMatchesValueType(string input, string pattern, string expected)
    {
        string json = $$"""
                         {
                           "seq": {
                             "left": { "read": "x" },
                             "right": {
                               "switch": {
                                 "scrutinee": { "var": "x" },
                                 "branches": [
                                   { "pattern": "{{pattern}}", "branch": { "write": { "const": 1 } } },
                                   { "pattern": { "wildcard": [] }, "branch": { "write": { "const": 0 } } }
                                 ]
                               }
                             }
                           }
                         }
                         """;

        Assert.Equal($"{expected}{Environment.NewLine}", Execute(json, input));
    }

    [Theory]
    [InlineData("7", "7", "1")]
    [InlineData("8", "7", "0")]
    [InlineData("\"hello\"", "\"hello\"", "1")]
    [InlineData("'a'", "\"a\"", "1")]
    [InlineData("\"world\"", "\"hello\"", "0")]
    [InlineData("[1, 2]", "{\"array\":[1,2]}", "1")]
    [InlineData("[1, 2, 3]", "{\"array\":[1,2]}", "0")]
    [InlineData("Node(1, [2])", "{\"sexp\":\"Node\",\"args\":[1,{\"array\":[2]}]}", "1")]
    [InlineData("Other(1, [2])", "{\"sexp\":\"Node\",\"args\":[1,{\"array\":[2]}]}", "0")]
    [InlineData("Node(1)", "{\"sexp\":\"Node\",\"args\":[]}", "0")]
    [InlineData("{}", "{\"sexp\":\"nil\",\"args\":[]}", "1")]
    public void SwitchMatchesLiteralsAndStructure(string input, string pattern, string expected)
    {
        string json = $$"""
                         {
                           "seq": {
                             "left": { "read": "x" },
                             "right": {
                               "switch": {
                                 "scrutinee": { "var": "x" },
                                 "branches": [
                                   { "pattern": {{pattern}}, "branch": { "write": { "const": 1 } } },
                                   { "pattern": { "wildcard": [] }, "branch": { "write": { "const": 0 } } }
                                 ]
                               }
                             }
                           }
                         }
                         """;

        Assert.Equal($"{expected}{Environment.NewLine}", Execute(json, input));
    }

    [Fact]
    public void SwitchBindingsAreLocalAndFailedBranchesDoNotBind()
    {
        const string json = """
                            {
                              "seq": {
                                "left": { "assn": { "dst": "x", "src": { "const": 9 } } },
                                "right": {
                                  "seq": {
                                    "left": {
                                      "switch": {
                                        "scrutinee": { "array": [{ "const": 1 }, { "const": 2 }] },
                                        "branches": [
                                          {
                                            "pattern": { "array": [{ "bind": { "name": "x", "pattern": "#int" } }, 0] },
                                            "branch": { "write": { "const": 0 } }
                                          },
                                          {
                                            "pattern": { "bind": { "name": "whole", "pattern": {
                                              "array": [{ "wildcard": [] }, { "bind": { "name": "y", "pattern": "#int" } }]
                                            } } },
                                            "branch": {
                                              "seq": {
                                                "left": { "write": { "var": "x" } },
                                                "right": {
                                                  "seq": {
                                                    "left": { "write": { "var": "whole" } },
                                                    "right": { "assn": { "dst": "result", "src": { "var": "y" } } }
                                                  }
                                                }
                                              }
                                            }
                                          },
                                          { "pattern": { "wildcard": [] }, "branch": { "write": { "const": 0 } } }
                                        ]
                                      }
                                    },
                                    "right": { "write": { "var": "result" } }
                                  }
                                }
                              }
                            }
                            """;

        Assert.Equal($"9{Environment.NewLine}[1; 2]{Environment.NewLine}2{Environment.NewLine}", Execute(json));
    }

    [Fact]
    public void NestedSwitchRestoresShadowedVariables()
    {
        const string json = """
                            {
                              "seq": {
                                "left": { "assn": { "dst": "x", "src": { "const": 9 } } },
                                "right": {
                                  "seq": {
                                    "left": {
                                      "switch": {
                                        "scrutinee": { "const": 1 },
                                        "branches": [{
                                          "pattern": { "bind": { "name": "x", "pattern": "#int" } },
                                          "branch": {
                                            "seq": {
                                              "left": {
                                                "switch": {
                                                  "scrutinee": { "const": 2 },
                                                  "branches": [{
                                                    "pattern": { "bind": { "name": "x", "pattern": "#int" } },
                                                    "branch": { "assn": { "dst": "x", "src": { "const": 3 } } }
                                                  }]
                                                }
                                              },
                                              "right": { "write": { "var": "x" } }
                                            }
                                          }
                                        }]
                                      }
                                    },
                                    "right": { "write": { "var": "x" } }
                                  }
                                }
                              }
                            }
                            """;

        Assert.Equal($"1{Environment.NewLine}9{Environment.NewLine}", Execute(json));
    }

    [Fact]
    public void SwitchBindingIsNotVisibleAfterBranch()
    {
        const string json = """
                            {
                              "seq": {
                                "left": {
                                  "switch": {
                                    "scrutinee": { "const": 1 },
                                    "branches": [{
                                      "pattern": { "bind": { "name": "x", "pattern": { "wildcard": [] } } },
                                      "branch": "skip"
                                    }]
                                  }
                                },
                                "right": { "write": { "var": "x" } }
                              }
                            }
                            """;

        Assert.Throws<UndefinedVariableException>(() => Execute(json));
    }

    [Fact]
    public void SwitchWithoutMatchingBranchThrows()
    {
        const string json = """
                            {
                              "switch": {
                                "scrutinee": { "const": 1 },
                                "branches": [{ "pattern": 2, "branch": "skip" }]
                              }
                            }
                            """;

        Assert.Throws<NoMatchingPatternException>(() => Execute(json));
    }

    [Theory]
    [InlineData("{}", "{}")]
    [InlineData("{1}", "{1}")]
    [InlineData("{1, 2, 3}", "{3, 2, 1}")]
    public void SwitchCanReverseList(string input, string expected)
    {
        const string json = """
                            {
                              "seq": {
                                "left": { "read": "list" },
                                "right": {
                                  "seq": {
                                    "left": { "assn": { "dst": "rev", "src": { "sexp": "nil", "args": [] } } },
                                    "right": {
                                      "seq": {
                                        "left": {
                                          "while": {
                                            "cond": { "binop": "!=", "left": { "var": "list" }, "right": { "sexp": "nil", "args": [] } },
                                            "body": {
                                              "switch": {
                                                "scrutinee": { "var": "list" },
                                                "branches": [{
                                                  "pattern": { "sexp": "cons", "args": [
                                                    { "bind": { "name": "h", "pattern": { "wildcard": [] } } },
                                                    { "bind": { "name": "tl", "pattern": { "wildcard": [] } } }
                                                  ] },
                                                  "branch": {
                                                    "seq": {
                                                      "left": { "assn": { "dst": "rev", "src": { "binop": ":", "left": { "var": "h" }, "right": { "var": "rev" } } } },
                                                      "right": { "assn": { "dst": "list", "src": { "var": "tl" } } }
                                                    }
                                                  }
                                                }]
                                              }
                                            }
                                          }
                                        },
                                        "right": { "write": { "var": "rev" } }
                                      }
                                    }
                                  }
                                }
                              }
                            }
                            """;

        Assert.Equal($"{expected}{Environment.NewLine}", Execute(json, input));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"bind\":{\"name\":\"x\"}}")]
    [InlineData("{\"array\":false}")]
    [InlineData("{\"sexp\":\"Node\"}")]
    [InlineData("{\"wildcard\":[1]}")]
    public void PatternParserRejectsInvalidPatterns(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);

        var parser = new PatternParser();

        Assert.IsType<PatternParseResult.Failure>(parser.Parse(document.RootElement));
    }

    [Theory]
    [InlineData("{ \"string\": \"x\" }", "{ \"const\": 42 }", "x42")]
    [InlineData("{ \"const\": 42 }", "{ \"string\": \"x\" }", "42x")]
    public void IntegerAndStringCanBeConcatenated(string left, string right, string expected)
    {
        var json = $$"""
                     {
                       "write": {
                         "binop": "+",
                         "left": {{left}},
                         "right": {{right}}
                       }
                     }
                     """;

        Assert.Equal($"{expected}{Environment.NewLine}", Execute(json));
    }

    [Theory]
    [InlineData("==", "[1, Node(2)]", "[1, Node(2)]", "1")]
    [InlineData("==", "[1, Node(2)]", "[1, Node(3)]", "0")]
    [InlineData("!=", "{1, 2}", "{1, 2}", "0")]
    [InlineData("!=", "Node(1)", "Other(1)", "1")]
    public void ComplexValuesAreComparedByContents(string operation, string left, string right, string expected)
    {
        var json = $$"""
                     {
                       "seq": {
                         "left": { "read": "left" },
                         "right": {
                           "seq": {
                             "left": { "read": "right" },
                             "right": {
                               "write": {
                                 "binop": "{{operation}}",
                                 "left": { "var": "left" },
                                 "right": { "var": "right" }
                               }
                             }
                           }
                         }
                       }
                     }
                     """;

        Assert.Equal($"{expected}{Environment.NewLine}", Execute(json, $"{left}\n{right}"));
    }

    [Fact]
    public void DeclaredVariablesAreInitializedAndShadowed()
    {
        const string json = """
                            {
                              "scope": {
                                "decls": [{"name": "x", "spec": "var"}],
                                "body": {
                                  "seq": {
                                    "left": {"write": {"var": "x"}},
                                    "right": {
                                      "seq": {
                                        "left": {"assn": {"dst": "x", "src": {"const": 3}}},
                                        "right": {
                                          "seq": {
                                            "left": {
                                              "scope": {
                                                "decls": [{"name": "x", "spec": "var"}],
                                                "body": {"seq": {"left": {"assn": {"dst": "x", "src": {"const": 8}}}, "right": {"write": {"var": "x"}}}}
                                              }
                                            },
                                            "right": {"write": {"var": "x"}}
                                          }
                                        }
                                      }
                                    }
                                  }
                                }
                              }
                            }
                            """;

        Assert.Equal($"0{Environment.NewLine}8{Environment.NewLine}3{Environment.NewLine}", Execute(json));
    }

    [Fact]
    public void RecursiveFunctionReturnsFactorial()
    {
        const string json = """
                            {
                              "scope": {
                                "decls": [
                                  {
                                    "name": "fact",
                                    "spec": {
                                      "fun": {
                                        "args": ["n"],
                                        "body": {
                                          "if": {
                                            "cond": {"binop": "<=", "left": {"var": "n"}, "right": {"const": 1}},
                                            "then": {"return": {"expr": {"const": 1}}},
                                            "else": {
                                              "return": {
                                                "expr": {
                                                  "binop": "*",
                                                  "left": {"var": "n"},
                                                  "right": {"call": {"fun": "fact", "args": [{"binop": "-", "left": {"var": "n"}, "right": {"const": 1}}]}}
                                                }
                                              }
                                            }
                                          }
                                        }
                                      }
                                    }
                                  }
                                ],
                                "body": {"write": {"call": {"fun": "fact", "args": [{"const": 5}]}}}
                              }
                            }
                            """;

        Assert.Equal($"120{Environment.NewLine}", Execute(json));
    }

    [Fact]
    public void FunctionUsesActiveCallerScope()
    {
        const string json = """
                            {
                              "scope": {
                                "decls": [
                                  {"name": "x", "spec": "var"},
                                  {"name": "get", "spec": {"fun": {"args": [], "body": {"return": {"expr": {"var": "x"}}}}}},
                                  {
                                    "name": "outer",
                                    "spec": {"fun": {"args": ["x"], "body": {"return": {"expr": {"call": {"fun": "get", "args": []}}}}}}
                                  }
                                ],
                                "body": {
                                  "seq": {
                                    "left": {"assn": {"dst": "x", "src": {"const": 7}}},
                                    "right": {
                                      "seq": {
                                        "left": {"write": {"call": {"fun": "outer", "args": [{"const": 42}]}}},
                                        "right": {"write": {"call": {"fun": "get", "args": []}}}
                                      }
                                    }
                                  }
                                }
                              }
                            }
                            """;

        Assert.Equal($"42{Environment.NewLine}7{Environment.NewLine}", Execute(json));
    }

    [Fact]
    public void NestedFunctionUsesLocalVariables()
    {
        const string json = """
                            {
                              "scope": {
                                "decls": [
                                  {
                                    "name": "outer",
                                    "spec": {
                                      "fun": {
                                        "args": ["n"],
                                        "body": {
                                          "scope": {
                                            "decls": [
                                              {
                                                "name": "inner",
                                                "spec": {
                                                  "fun": {
                                                    "args": [],
                                                    "body": {"return": {"expr": {"binop": "+", "left": {"var": "n"}, "right": {"const": 2}}}}
                                                  }
                                                }
                                              }
                                            ],
                                            "body": {"return": {"expr": {"call": {"fun": "inner", "args": []}}}}
                                          }
                                        }
                                      }
                                    }
                                  }
                                ],
                                "body": {"write": {"call": {"fun": "outer", "args": [{"const": 8}]}}}
                              }
                            }
                            """;

        Assert.Equal($"10{Environment.NewLine}", Execute(json));
    }

    [Fact]
    public void ReturnUnwindsLoopAndSwitchScopes()
    {
        const string json = """
                            {
                              "scope": {
                                "decls": [
                                  {"name": "x", "spec": "var"},
                                  {
                                    "name": "run",
                                    "spec": {
                                      "fun": {
                                        "args": [],
                                        "body": {
                                          "while": {
                                            "cond": {"const": 1},
                                            "body": {
                                              "scope": {
                                                "decls": [{"name": "y", "spec": "var"}],
                                                "body": {
                                                  "switch": {
                                                    "scrutinee": {"const": 9},
                                                    "branches": [
                                                      {
                                                        "pattern": {"bind": {"name": "x", "pattern": {"wildcard": []}}},
                                                        "branch": {"return": {"expr": {"var": "x"}}}
                                                      }
                                                    ]
                                                  }
                                                }
                                              }
                                            }
                                          }
                                        }
                                      }
                                    }
                                  }
                                ],
                                "body": {
                                  "seq": {
                                    "left": {"assn": {"dst": "x", "src": {"const": 4}}},
                                    "right": {"seq": {"left": {"write": {"call": {"fun": "run", "args": []}}}, "right": {"write": {"var": "x"}}}}
                                  }
                                }
                              }
                            }
                            """;

        Assert.Equal($"9{Environment.NewLine}4{Environment.NewLine}", Execute(json));
    }

    [Fact]
    public void CallStatementAndEmptyReturn()
    {
        const string json = """
                            {
                              "scope": {
                                "decls": [
                                  {"name": "x", "spec": "var"},
                                  {
                                    "name": "set",
                                    "spec": {
                                      "fun": {
                                        "args": [],
                                        "body": {
                                          "seq": {
                                            "left": {"assn": {"dst": "x", "src": {"const": 6}}},
                                            "right": {"seq": {"left": {"return": ""}, "right": {"assn": {"dst": "x", "src": {"const": 99}}}}}
                                          }
                                        }
                                      }
                                    }
                                  },
                                  {"name": "empty", "spec": {"fun": {"args": [], "body": "skip"}}}
                                ],
                                "body": {
                                  "seq": {
                                    "left": {"call": {"fun": "set", "args": []}},
                                    "right": {
                                      "seq": {
                                        "left": {"write": {"var": "x"}},
                                        "right": {
                                          "seq": {
                                            "left": {"write": {"call": {"fun": "set", "args": []}}},
                                            "right": {"write": {"call": {"fun": "empty", "args": []}}}
                                          }
                                        }
                                      }
                                    }
                                  }
                                }
                              }
                            }
                            """;

        Assert.Equal($"6{Environment.NewLine}0{Environment.NewLine}0{Environment.NewLine}", Execute(json));
    }

    [Fact]
    public void DuplicateVariableDeclarationFails()
    {
        const string json = """
                            {"scope": {"decls": [{"name": "x", "spec": "var"}, {"name": "x", "spec": "var"}], "body": "skip"}}
                            """;

        Assert.Throws<DuplicateDeclarationException>(() => Execute(json));
    }

    [Fact]
    public void WrongArgumentCountFails()
    {
        const string json = """
                            {
                              "scope": {
                                "decls": [{"name": "f", "spec": {"fun": {"args": ["x"], "body": "skip"}}}],
                                "body": {"call": {"fun": "f", "args": []}}
                              }
                            }
                            """;

        Assert.Throws<ArgumentCountException>(() => Execute(json));
    }

    [Fact]
    public void ElementAssignmentEvaluatesIndexBeforeValue()
    {
        const string json = """
                            {
                              "scope": {
                                "decls": [
                                  {"name": "a", "spec": "var"},
                                  {"name": "i", "spec": "var"},
                                  {"name": "next", "spec": {"fun": {"args": [], "body": {
                                    "seq": {
                                      "left": {"assn": {"dst": "i", "src": {"const": 1}}},
                                      "right": {"return": {"expr": {"var": "i"}}}
                                    }
                                  }}}}
                                ],
                                "body": {"seq": {
                                  "left": {"read": "a"},
                                  "right": {"seq": {
                                    "left": {"set": {
                                      "context": {"var": "a"},
                                      "index": {"call": {"fun": "next", "args": []}},
                                      "value": {"var": "i"}
                                    }},
                                    "right": {"write": {"index": {"array": {"var": "a"}, "index": {"const": 1}}}}
                                  }}
                                }}
                              }
                            }
                            """;

        Assert.Equal($"1{Environment.NewLine}", Execute(json, "[0, 0]"));
    }

    private static string Execute(
        string json,
        string input = "")
    {
        var binaryOperationParser = new BinaryOperationParser(
            new BinaryOperationChainFactory()
        );

        var expressionParser = new ExpressionParser(
            new ExpressionChainFactory(binaryOperationParser)
        );

        var statementParser = new StatementParser(
            new StatementChainFactory(expressionParser)
        );

        using JsonDocument document = JsonDocument.Parse(json);

        var result = statementParser.Parse(document.RootElement);

        var success =
            Assert.IsType<StatementParseResult.Success>(result);

        using var reader = new StringReader(input);
        using var writer = new StringWriter();

        var context = new InterpreterContext(
            reader,
            writer
        );

        success.Statement.Execute(context);

        return writer.ToString();
    }
}
