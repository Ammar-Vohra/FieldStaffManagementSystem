
import {
    ResponsiveContainer,
    PieChart,
    Pie,
    Cell,
    Tooltip,
    Legend,
    BarChart,
    Bar,
    CartesianGrid,
    XAxis,
    YAxis,
} from "recharts";

const COLORS = [
    "#16a34a",
    "#eab308",
    "#3b82f6",
    "#dc2626",
    "#8b5cf6",
];

function ChatChart({ chart }) {
    if (!chart || !chart.data?.length) {
        return null;
    }

    const isPieChart = chart.type === "pie";
    const isBarChart = chart.type === "bar";

    if (!isPieChart && !isBarChart) {
        return null;
    }

    return (
        <div className="mt-3 w-full rounded-lg border
            border-gray-200 bg-white p-3">

            <h4 className="mb-3 text-sm font-semibold text-gray-800">
                {chart.title}
            </h4>

            <div className="h-64 w-full">
                <ResponsiveContainer width="100%" height="100%">

                    {isPieChart ? (
                        <PieChart>
                            <Pie
                                data={chart.data}
                                dataKey="value"
                                nameKey="label"
                                cx="50%"
                                cy="50%"
                                outerRadius={80}
                                label={({ name, percent }) =>
                                    `${name}: ${(percent * 100).toFixed(0)}%`
                                }
                            >
                                {chart.data.map((entry, index) => (
                                    <Cell
                                        key={`${entry.label}-${index}`}
                                        fill={COLORS[index % COLORS.length]}
                                    />
                                ))}
                            </Pie>

                            <Tooltip />
                            <Legend />
                        </PieChart>
                    ) : (
                        <BarChart
                            data={chart.data}
                            margin={{
                                top: 10,
                                right: 10,
                                left: 0,
                                bottom: 10,
                            }}
                        >
                            <CartesianGrid strokeDasharray="3 3" />

                            <XAxis
                                dataKey="label"
                                tick={{ fontSize: 11 }}
                                interval={0}
                            />

                            <YAxis
                                domain={[0, 100]}
                                tick={{ fontSize: 11 }}
                                tickFormatter={(value) => `${value}%`}
                            />

                            <Tooltip
                                formatter={(value) => [
                                    `${value}%`,
                                    "Completion Rate",
                                ]}
                            />

                            <Bar
                                dataKey="value"
                                fill="#2563eb"
                                radius={[5, 5, 0, 0]}
                            />
                        </BarChart>
                    )}

                </ResponsiveContainer>
            </div>
        </div>
    );
}

export default ChatChart;
