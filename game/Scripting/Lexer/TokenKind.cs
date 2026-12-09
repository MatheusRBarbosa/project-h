namespace ProjectH.Scripting.Lexer;

internal enum TokenKind
{
    // Layout. The lexer turns the indentation of each line into these, so the parser never looks at spaces.
    Newline,            // the end of a line that has a statement on it
    Indent,             // the line is indented further than the line before: a block opens
    Dedent,             // the line goes back to the indentation of an enclosing block: one block closes
    IndentationError,   // the indentation of the line is wrong; Token.Text is the message for the player
    EndOfFile,

    // Values and names.
    Number,             // Token.Value is the double
    String,             // Token.Value is the text, with the escapes already replaced
    Name,

    // Keywords.
    Var,
    If,
    Elif,
    Else,
    While,
    For,
    In,
    And,
    Or,
    Not,
    True,
    False,
    Null,
    Function,
    Return,
    Class,
    Import,
    Public,
    Private,
    This,
    RunOnce,

    // Reserved words: the lexer knows them, the parser does not support them yet.
    Break,
    Continue,

    // Punctuation.
    LeftParen,
    RightParen,
    Comma,
    Colon,
    Dot,                // the '.' of Name.member and this.member
    Assign,             // =

    // Operators.
    Plus,
    Minus,
    Star,
    Slash,
    Percent,
    Equal,              // ==
    NotEqual,           // !=
    Less,
    LessEqual,
    Greater,
    GreaterEqual,
}
