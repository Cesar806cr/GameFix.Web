SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Factura', N'U') IS NULL
    BEGIN
        ;THROW 50000, 'No se encontro la tabla dbo.Factura.', 1;
    END;

    IF OBJECT_ID(N'dbo.EstadoReserva', N'U') IS NULL
    BEGIN
        ;THROW 50001, 'No se encontro la tabla dbo.EstadoReserva.', 1;
    END;

    IF COL_LENGTH(N'dbo.Factura', N'MetodoPago') IS NULL
        ALTER TABLE dbo.Factura ADD MetodoPago nvarchar(20) NULL;

    IF COL_LENGTH(N'dbo.Factura', N'MontoRecibido') IS NULL
        ALTER TABLE dbo.Factura ADD MontoRecibido decimal(12, 2) NULL;

    IF COL_LENGTH(N'dbo.Factura', N'Vuelto') IS NULL
        ALTER TABLE dbo.Factura ADD Vuelto decimal(12, 2) NULL;

    IF NOT EXISTS (
        SELECT 1
        FROM sys.check_constraints
        WHERE name = N'CK_Factura_Pago'
          AND parent_object_id = OBJECT_ID(N'dbo.Factura', N'U')
    )
    BEGIN
        -- Compile the constraint after the new columns have been added.
        EXEC sys.sp_executesql N'
            ALTER TABLE dbo.Factura WITH CHECK
                ADD CONSTRAINT CK_Factura_Pago
                CHECK (
                    (MetodoPago IS NULL AND MontoRecibido IS NULL AND Vuelto IS NULL)
                    OR (
                        MetodoPago IS NOT NULL
                        AND MetodoPago = N''Efectivo''
                        AND MontoRecibido IS NOT NULL
                        AND Vuelto IS NOT NULL
                        AND MontoRecibido >= Total
                        AND Vuelto = MontoRecibido - Total
                    )
                    OR (
                        MetodoPago IS NOT NULL
                        AND MetodoPago = N''Tarjeta''
                        AND MontoRecibido IS NOT NULL
                        AND Vuelto IS NOT NULL
                        AND MontoRecibido = Total
                        AND Vuelto = 0
                    )
                );';
    END;

    IF NOT EXISTS (
        SELECT 1
        FROM dbo.EstadoReserva
        WHERE Nombre = N'En proceso'
    )
    BEGIN
        DECLARE @estadoEnProcesoId int =
            (SELECT ISNULL(MAX(EstadoReservaId), 0) + 1
             FROM dbo.EstadoReserva);

        INSERT INTO dbo.EstadoReserva
            (EstadoReservaId, Nombre, ColorHexadecimal, Descripcion)
        VALUES
            (@estadoEnProcesoId, N'En proceso', N'#17A2B8', N'Servicio en proceso');
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
