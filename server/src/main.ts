import express from "express";

const app = express();
app.use(express.json());

app.get("/", (req, res) => {
    res.send(`gud gud ${req.ip}!?`);
});

app.listen(Number(process.env.PORT) || 3000, () => {
    console.log(
        `Server is running on port http://localhost:${process.env.PORT || 3000}`,
    );
});
