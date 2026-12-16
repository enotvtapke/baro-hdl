grammar Baro;

@lexer::members {
    int _depth = 0;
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

macro : PUB? MACRO IDENT 
    ('[' (settings+=macroParam (',' settings+=macroParam)*)? ']')? 
    '(' (params+=macroParam (',' params+=macroParam)*)? ')' macroBody ;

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

// TODO add integer division
// TODO add lambda literals
expr 
    : STRING                                                            # StringLiteralExpr
    | neg='-'? DECIMAL                                                  # IntLiteralExpr
    | neg='-'? FLOAT                                                    # FloatLiteralExpr
    | value=(TRUE | FALSE)                                              # BoolLiteralExpr
    | structLiteral                                                     # StructLiteralExpr
    | IDENT                                                             # ReferenceExpr
    | block                                                             # BlockExpr
    | op=('-' | '+' | '!') expr                                         # UnaryExpr
    | expr macroCallArgs                                                # CallExpr
    | '(' expr ')'                                                      # ParenExpr
    | expr NEWLINE* '.' IDENT                                           # DotExpr
    | l=expr op=('*' | '/' | '%')            NEWLINE* r=expr            # MulDivModExpr
    | l=expr op=('+' | '-')                  NEWLINE* r=expr            # AddSubExpr
    | l=expr op=('==' | '!=' | '<=' | '<' | '>=' | '>') NEWLINE* r=expr # CompExpr
    | l=expr op='&&'                         NEWLINE* r=expr            # AndExpr
    | l=expr op='^^'                         NEWLINE* r=expr            # XorExpr
    | l=expr op='||'                         NEWLINE* r=expr            # OrExpr
    ;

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

NEWLINE : ( [ \t]* ('\r'? '\n') )+ { if (_depth > 0) Skip(); } ;
LINE_COMMENT : '//' ~[\r\n]* -> skip ;
WS : [ \t]+ -> skip ;

IDENT: [A-Za-z_][a-zA-Z_0-9]* ;
DECIMAL: [0-9]+ ;
FLOAT: DECIMAL[.]DECIMAL ;
// TODO add escaping
STRING: '"' (~["])* '"' ;
