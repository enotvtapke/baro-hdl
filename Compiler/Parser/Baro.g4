grammar Baro;

baroModule : (baroImport NEWLINE)* (const NEWLINE | macro NEWLINE)* (inputDeclStmt NEWLINE)* (varDefStmt NEWLINE)* EOF;

baroImport : IMPORT path=STRING (AS alias=LIDENT)?;

const : PUB? CONST UIDENT '=' expr ;

macro : PUB? MACRO UIDENT '(' (macroParam (',' macroParam)*)? ')' block;

macroParam : LIDENT ('=' expr)? ;
macroArg : ((LIDENT | UIDENT) '=')? expr ;
macroConstArg : (UIDENT '=')? expr ;

block : '{' (varDefStmt NEWLINE)* '}' ;

expr :
    primary                                        # PrimaryExpr
    | macroCall                                    # CallExpr
    | '(' expr ')'                                 # ParenExpr
    | LIDENT '.' LIDENT                            # WireAccessExpr
    | LIDENT '.' UIDENT                            # ModuleAccessExpr
    | expr op=('*' | '/' | '%') expr               # MulDivModExpr
    | expr op=('+' | '-') expr                     # AddSubExpr
    | expr op=('==' | '!=' | '<=' | '<' | '>=' | '>') expr # CompExpr
    | expr op='&&' expr                            # AndExpr
    | expr op='^^' expr                            # XorExpr
    | expr op='||' expr                            # OrExpr
    ;
    
macroCall : UIDENT ('[' (macroConstArg (',' macroConstArg)*)? ']')? '(' (macroArg (',' macroArg)*)? ')' ;

primary : STRING | DECIMAL | LIDENT | UIDENT ;

varDefStmt : OUT? LIDENT '=' expr ;

inputDeclStmt : INPUT LIDENT;

MACRO: 'macro';
IMPORT: 'import';
AS: 'as';
CONST: 'const';
INPUT: 'input';
OUT: 'output';
PUB: 'pub';

NEWLINE : ';' ; 
LINE_COMMENT : '//' (~[\r\n])* -> skip;
WS : [ \n\r\t]+ -> skip;

//IDENT: [A-Za-z_][a-zA-Z_0-9]* ;
UIDENT: [A-Z][a-zA-Z_0-9]* ;
LIDENT: [a-z][a-zA-Z_0-9]* ;
DECIMAL: [0-9]+ ;
STRING: '"'(~["])*'"';
