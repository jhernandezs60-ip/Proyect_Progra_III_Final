USE VentasDB;
GO

INSERT INTO Vendedores (Nombre)
VALUES
('Karla'),
('Victoria'),
('Daylin'),
('María'),
('José'),
('Marlon'),
('Samuel'),
('Fernanda'),
('Diego'),
('Gabriela');
GO

SELECT * FROM Vendedores
ORDER BY IdVendedor;