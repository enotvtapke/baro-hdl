grammar Baro;

@lexer::members {
    int _depth = 0;
    readonly System.Collections.Generic.Stack<int> _enclosingDepths = new();
}

baroModule
    : sep? (topLevel (sep topLevel)*)? sep? EOF
    ;

// TODO add syntax for explicit main as an alternative to compiler generated main. Make main nullable and do not create 
// that when there is neither explicit definition nor inputs or statements 
topLevel
    : baroImport
    | const
    | macro
    | inputDecl
    | stmt
    ;

baroImport : IMPORT path=STRING (AS alias=IDENT)? ;

const : PUB? CONST IDENT '=' NEWLINE* expr ;

macro : PUB? MACRO IDENT macroSettings? macroArgs macroBody ;

macroSettings : '[' (settings+=macroParam (',' settings+=macroParam)*)? ']' ;

macroArgs : '(' (params+=macroParam (',' params+=macroParam)*)? ')' ;

macroBody
    : block    # MacroBlockBody
    | '=' expr # MacroExprBody
    ;

macroParam : IDENT ('=' NEWLINE* expr)? ;

block : '{' sep? (blockElem (sep blockElem)*)? sep? '}' ;

blockElem
    : const # ConstBlockElem
    | macro # MacroBlockElem
    | stmt  # StmtBlockElem
    ;

inputDecl : INPUT IDENT ;

stmt 
    : IDENT '=' NEWLINE* expr # DefineVarStmt
    | expr                    # ExprStmt
    ;

expr 
    : value=(STRING | RAW_STRING)                                       # StringLiteralExpr
    | neg='-'? DECIMAL                                                  # IntLiteralExpr
    | neg='-'? FLOAT                                                    # FloatLiteralExpr
    | value=(TRUE | FALSE)                                              # BoolLiteralExpr
    | structLiteral                                                     # StructLiteralExpr
    | lambdaLiteral                                                     # LambdaLiteralExpr
    | NOT_CONNECTED                                                     # NotConnectedExpr
    | IDENT                                                             # ReferenceExpr
    | block                                                             # BlockExpr
    | expr macroCallArgs                                                # CallExpr
    | '(' expr ')'                                                      # ParenExpr
    | expr NEWLINE* '.' IDENT                                           # DotExpr
    | op=('-' | '+' | '!') expr                                         # UnaryExpr
    | l=expr op=('*' | '/' | '%')            NEWLINE* r=expr            # MulDivModExpr
    | l=expr op=('+' | '-')                  NEWLINE* r=expr            # AddSubExpr
    | l=expr op=('==' | '!=' | '<=' | '<' | '>=' | '>') NEWLINE* r=expr # CompExpr
    | l=expr op='&&'                         NEWLINE* r=expr            # AndExpr
    | l=expr op='^^'                         NEWLINE* r=expr            # XorExpr
    | l=expr op='||'                         NEWLINE* r=expr            # OrExpr
    ;

lambdaLiteral : macroSettings? macroArgs macroBody ;

structLiteral : '{' sep? (structLiteralField (',' sep? structLiteralField)*)? ','? sep? '}' ;

structLiteralField : IDENT ':' sep? expr | IDENT ; // TODO support expr.IDENT form where ident becomes field name

macroCallArgs : ('[' (settings+=macroCallArg (',' settings+=macroCallArg)*)? ']')? '(' (args+=macroCallArg (',' args+=macroCallArg)*)? ')' ;

macroCallArg : (IDENT '=')? expr ;

sep : NEWLINE+ ;

MACRO: 'macro';
IMPORT: 'import';
AS: 'as';
CONST: 'const';
INPUT: 'input';
PUB: 'pub';
TRUE: 'true';
FALSE: 'false';

LPAREN : '(' { _depth++; } ;
RPAREN : ')' { _depth--; } ;
LBRACK : '[' { _depth++; } ;
RBRACK : ']' { _depth--; } ;
LBRACE : '{' { _enclosingDepths.Push(_depth); _depth = 0; } ;
RBRACE : '}' { _depth = _enclosingDepths.TryPop(out var depth) ? depth : 0; } ;

NEWLINE : ( [ \t]* ('\r'? '\n') )+ { if (_depth > 0) Skip(); } ;
LINE_COMMENT : '//' ~[\r\n]* -> skip ;
WS : [ \t]+ -> skip ;

NOT_CONNECTED: '_';
RAW_STRING: 'r"' ('""' | ~["])* '"' ;
IDENT: [A-Za-z_][a-zA-Z_0-9]* ;
DECIMAL: [0-9]+ ;
FLOAT: DECIMAL[.]DECIMAL ;
STRING: '"' ('\\' . | ~["\\])* '"' ;
